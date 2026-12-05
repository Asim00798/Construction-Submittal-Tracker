using System.Net.Mime;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using SubmittalTracker.Application.Shared.Constants;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Web.Middleware;

/// <summary>
/// Global exception handler. Catches all unhandled exceptions that escape the
/// pipeline, logs them at the appropriate level, maps them to HTTP status codes
/// per Application Design §4.2.4, and renders either a JSON ProblemDetails
/// response or an HTML error page.
/// <para>
/// Implements EH-01 through EH-05 from Application Design §4.2.5. This is the
/// <b>sole</b> place in the application where exceptions are translated to HTTP
/// status codes; controllers and services must not catch-and-translate themselves
/// (EH-05).
/// </para>
/// <para>
/// Must be registered <b>after</b> <c>CorrelationIdMiddleware</c> (so the
/// correlation ID is in scope when exceptions are caught) and <b>before</b>
/// <c>UseHttpsRedirection</c>, <c>UseStaticFiles</c>, <c>UseRouting</c>,
/// <c>UseAuthentication</c>, and <c>UseEndpoints</c> (EH-01). Otherwise exceptions
/// thrown by those middlewares will not be caught and logged, or the correlation
/// ID will be missing from the error response.
/// </para>
/// <para>
/// The HTML error path re-executes the pipeline to <c>/Home/Error</c>, which must
/// be a <c>[AllowAnonymous]</c> MVC action that reads the exception context from
/// <see cref="HttpContext.Items"/> using the keys in <see cref="ErrorItemKeys"/>.
/// The action may return <c>View(...)</c> normally — this middleware restores the
/// mapped status code after re-execution, so an accidental 200 from MVC is
/// corrected.
/// </para>
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    /// <summary>
    /// MVC path that renders the HTML error page. The action reads the exception
    /// context from <see cref="HttpContext.Items"/> using <see cref="ErrorItemKeys"/>.
    /// </summary>
    private const string ErrorPath = "/Home/Error";

    /// <summary>
    /// Response header set by <c>CorrelationIdMiddleware</c>. Restored here after
    /// <see cref="ResetResponse"/> clears the header collection.
    /// </summary>
    private const string CorrelationIdHeader = "X-Correlation-ID";

    /// <summary>
    /// Sentinel placed in <see cref="HttpContext.Items"/> while the pipeline is being
    /// re-executed. Prevents infinite recursion if the error page itself throws.
    /// </summary>
    private static readonly object HandlingKey = new();

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    // ── Exception handling ──────────────────────────────────────────

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        // Guard against recursion — the error page itself threw.
        if (context.Items.ContainsKey(HandlingKey))
        {
            LogRecursiveFailure(context, ex);
            await WritePlainTextFallbackAsync(context, StatusCodes.Status500InternalServerError);
            return;
        }

        var statusCode = MapToStatusCode(ex);
        var logLevel = ClassifyLogLevel(statusCode);
        var correlationId = context.Items[ContextKeys.CorrelationId] as string;

        LogException(context, ex, statusCode, logLevel, correlationId);

        // If the response has already started streaming, we cannot render anything.
        if (context.Response.HasStarted)
        {
            _logger.LogWarning(
                "Response already started for {Method} {Path}; cannot render error page.",
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty);
            return;
        }

        // Reset the response state so the error rendering has a clean slate.
        ResetResponse(context, statusCode, correlationId);

        // Content negotiation — EH-02 ("renders ... error page or JSON response").
        if (WantsJson(context.Request))
        {
            await WriteProblemDetailsAsync(context, ex, statusCode, correlationId);
            return;
        }

        await ReExecuteToErrorPageAsync(context, ex, statusCode, correlationId);
    }

    // ── Logging ─────────────────────────────────────────────────────

    private void LogException(
        HttpContext context,
        Exception ex,
        int statusCode,
        LogLevel logLevel,
        string? correlationId)
    {
        _logger.Log(
            logLevel,
            ex,
            "Unhandled exception for {Method} {Path} " +
            "(StatusCode={StatusCode}, ExceptionType={ExceptionType}, CorrelationId={CorrelationId})",
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            statusCode,
            ex.GetType().FullName,
            correlationId ?? "unknown");
    }

    private void LogRecursiveFailure(HttpContext context, Exception ex)
    {
        _logger.LogCritical(
            ex,
            "Exception thrown while rendering the error page for {Method} {Path}. " +
            "Falling back to plain-text 500 response. CorrelationId={CorrelationId}.",
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            context.Items[ContextKeys.CorrelationId] as string ?? "unknown");
    }

    // ── Status code and log level mapping ───────────────────────────

    /// <summary>
    /// Maps an exception to its HTTP status code per Application Design §4.2.4.
    /// </summary>
    private static int MapToStatusCode(Exception ex) => ex switch
    {
        // 400 — Domain validation and state errors
        DomainException => StatusCodes.Status400BadRequest,

        // 404 — Resource not found
        NotFoundException => StatusCodes.Status404NotFound,

        // 403 — Authorization failures
        AuthorizationException => StatusCodes.Status403Forbidden,

        // 409 — Concurrency and business conflicts
        ConcurrencyConflictException => StatusCodes.Status409Conflict,
        ConflictException => StatusCodes.Status409Conflict,

        // 500 — Everything else
        _ => StatusCodes.Status500InternalServerError
    };

    /// <summary>
    /// Determines the log level per Application Design §4.4.2 and §4.3 (AZ-04):
    /// 4xx → Warning (recoverable anomaly); 5xx → Error (requires attention).
    /// </summary>
    private static LogLevel ClassifyLogLevel(int statusCode) =>
        statusCode >= 500 ? LogLevel.Error : LogLevel.Warning;

    // ── JSON response (content negotiation) ─────────────────────────

    private static async Task WriteProblemDetailsAsync(
        HttpContext context,
        Exception ex,
        int statusCode,
        string? correlationId)
    {
        // RFC 7807 instance is intentionally omitted: the correlationId extension
        // identifies the specific occurrence; request-path would just duplicate the
        // endpoint identity and misrepresent the field's purpose.
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = ReasonPhrases.GetReasonPhrase(statusCode),
            Detail = BuildClientDetail(ex),
        };

        if (correlationId is not null)
        {
            problem.Extensions["correlationId"] = correlationId;
        }

        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
    }

    /// <summary>
    /// Detail text safe to expose to the client. Known exception types expose their
    /// message (they are already user-facing by design — see Domain Design §4.6
    /// DE-03). Unknown exception types expose nothing (no stack traces, no internal
    /// state; EH-04).
    /// </summary>
    private static string? BuildClientDetail(Exception ex) => ex switch
    {
        DomainException or NotFoundException or AuthorizationException
            or ConcurrencyConflictException or ConflictException => ex.Message,
        _ => null
    };

    // ── HTML response (pipeline re-execution) ───────────────────────

    private async Task ReExecuteToErrorPageAsync(
        HttpContext context,
        Exception ex,
        int statusCode,
        string? correlationId)
    {
        // Signal that we're inside error handling — protects against recursion.
        context.Items[HandlingKey] = true;

        // Publish exception context for the MVC error action to consume.
        context.Items[ErrorItemKeys.Exception] = ex;
        context.Items[ErrorItemKeys.StatusCode] = statusCode;
        context.Items[ErrorItemKeys.IsDevelopment] = _environment.IsDevelopment();
        context.Items[ErrorItemKeys.CorrelationId] = correlationId;

        // Redirect the pipeline to the error action.
        context.Request.Path = ErrorPath;
        context.Request.Method = HttpMethods.Get;

        // Reset routing state so the new path is matched cleanly.
        context.SetEndpoint(null);
        var routeValuesFeature = context.Features.Get<IRouteValuesFeature>();
        if (routeValuesFeature is not null)
        {
            routeValuesFeature.RouteValues = null!;
        }

        try
        {
            // Re-run downstream middleware with the new path. Routing will match
            // the error action; MVC renders Views/Shared/Error.cshtml.
            await _next(context);

            // MVC may have reset the status code to 200 when the error action
            // returned a plain View(...). Restore the mapped status so callers and
            // monitoring see the correct outcome.
            if (!context.Response.HasStarted)
                context.Response.StatusCode = statusCode;
        }
        catch (Exception innerEx)
        {
            // The error page itself threw. Log and fall back.
            _logger.LogCritical(
                innerEx,
                "Error page rendering threw for {Path}. Falling back to plain-text response. " +
                "CorrelationId={CorrelationId}.",
                context.Request.Path.Value ?? string.Empty,
                correlationId ?? "unknown");

            await WritePlainTextFallbackAsync(context, statusCode);
        }
    }

    // ── Response helpers ────────────────────────────────────────────

    /// <summary>
    /// Clears response state so error rendering starts clean, then restores the
    /// correlation-ID header that <c>CorrelationIdMiddleware</c> set on the response
    /// before the exception occurred. Without the restore, clients scraping headers
    /// lose the diagnostic link to server logs.
    /// </summary>
    private static void ResetResponse(
        HttpContext context, int statusCode, string? correlationId)
    {
        context.Response.Headers.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentLength = null;
        context.Response.ContentType = null;

        if (correlationId is not null)
            context.Response.Headers[CorrelationIdHeader] = correlationId;
    }

    private static async Task WritePlainTextFallbackAsync(HttpContext context, int statusCode)
    {
        if (context.Response.HasStarted) return;

        var correlationId = context.Items[ContextKeys.CorrelationId] as string;

        context.Response.Headers.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentLength = null;
        context.Response.ContentType = MediaTypeNames.Text.Plain;

        if (correlationId is not null)
            context.Response.Headers[CorrelationIdHeader] = correlationId;

        await context.Response.WriteAsync(
            "An unexpected error occurred while processing your request.");
    }

    // ── Content negotiation ─────────────────────────────────────────

    private static bool WantsJson(HttpRequest request)
    {
        // Common AJAX marker set by jQuery, fetch wrappers, etc.
        if (request.Headers.TryGetValue("X-Requested-With", out var xrw)
            && xrw.ToString().Equals("XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var accept = request.Headers.Accept.ToString();
        if (string.IsNullOrWhiteSpace(accept)) return false;

        return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase)
            || accept.Contains("application/problem+json", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Keys used to pass exception context from <see cref="GlobalExceptionMiddleware"/>
/// to the MVC error action. Centralized so the middleware and the action stay in
/// sync without a shared string literal.
/// </summary>
public static class ErrorItemKeys
{
    /// <summary>The caught <see cref="Exception"/> instance.</summary>
    public const string Exception = "Error:Exception";

    /// <summary>The HTTP status code mapped from the exception.</summary>
    public const string StatusCode = "Error:StatusCode";

    /// <summary>Whether the app is running in Development (controls detail display).</summary>
    public const string IsDevelopment = "Error:IsDevelopment";

    /// <summary>The correlation ID for the failing request (displayed to the user).</summary>
    public const string CorrelationId = "Error:CorrelationId";
}