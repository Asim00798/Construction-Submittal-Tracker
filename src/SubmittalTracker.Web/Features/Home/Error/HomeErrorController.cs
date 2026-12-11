using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Web.Middleware;
using SubmittalTracker.Web.Shared.ViewModels.Feedback;

namespace SubmittalTracker.Web.Features.Home.Error;

public sealed class HomeErrorController : Controller
{
    /// <summary>
    /// Re-execution target for <c>UseStatusCodePagesWithReExecute</c>. Renders the
    /// 403 view for authorization failures; the 404 view for everything else.
    /// <para>
    /// <b>Route fix:</b> the class was split from the original <c>HomeController</c>
    /// during the feature-folder migration, but the middleware path stayed
    /// <c>/Home/Status</c>. Under conventional routing that path resolved to
    /// <c>HomeController.Status</c> (no longer exists) and re-execution silently
    /// 404'd. The <c>[Route]</c> attribute below maps the action back to the path
    /// the middleware targets so the custom error page renders again.
    /// </para>
    /// </summary>
    [Route("home/status")]
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Status(int code)
    {
        // Step 1 — Preserve the original status code on the re-executed response.
        ApplyResponseStatusCode(code);

        // Step 2 — Render the error view appropriate for this status code.
        return RenderStatusCodeView(code);
    }

    /// <summary>
    /// Re-execution target for <see cref="Middleware.GlobalExceptionMiddleware"/>.
    /// Renders the error view with the exception context published by the middleware.
    /// <para>
    /// <b>Route fix:</b> same as <see cref="Status"/> — mapped to <c>/home/error</c>
    /// so <c>GlobalExceptionMiddleware.ErrorPath</c> resolves correctly after the
    /// controller split.
    /// </para>
    /// </summary>
    [Route("home/error")]
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        // Step 1 — Extract the exception context published by the middleware.
        var (statusCode, showDetail, correlationId, exception) = ExtractErrorContext();

        // Step 2 — Build the error view model.
        var model = BuildErrorViewModel(statusCode, showDetail, correlationId, exception);

        // Step 3 — Render the error view.
        return RenderErrorView(model);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Read-only actions: no short-circuit contract. Both actions produce a view
    // unconditionally — they are the framework's terminal re-execution targets,
    // so there are no failure paths to guard against. All branching lives inside
    // the step helpers (the switch in RenderStatusCodeView, the ternary in
    // BuildErrorViewModel).

    /// <summary>
    /// Step 1 of <see cref="Status"/> — writes the original status code back onto
    /// the response. <c>UseStatusCodePagesWithReExecute</c> resets the status to
    /// 200 before re-executing (to allow the new response to have its own status),
    /// so without this the re-executed error page would be served with HTTP 200
    /// instead of the original 404/403/500 — confusing monitoring, caches, and
    /// crawlers.
    /// </summary>
    /// <param name="code">The status code passed on the re-execution query string.</param>
    private void ApplyResponseStatusCode(int code) => Response.StatusCode = code;

    /// <summary>
    /// Step 2 of <see cref="Status"/> — dispatches to the view appropriate for the
    /// status code: <c>AccessDenied</c> for 403, <c>NotFound</c> for everything else.
    /// <para>
    /// <b>Known limitation:</b> the fallback catches 500 as well as 404. In practice
    /// 500s flow through <see cref="Error"/> (via <c>GlobalExceptionMiddleware</c>),
    /// not through this action, so the case is latent. If a future middleware ever
    /// re-executes a 500 to <c>/home/status</c>, the user would see a "Not found"
    /// page with a 500 status code — a mismatch worth addressing then.
    /// </para>
    /// </summary>
    /// <param name="code">The status code passed on the re-execution query string.</param>
    /// <returns>The 403 view for 403, the 404 view for any other code.</returns>
    private IActionResult RenderStatusCodeView(int code)
    {
        return code switch
        {
            StatusCodes.Status403Forbidden
                => View("~/Shared/Views/Errors/AccessDenied.cshtml"),
            _ => View("~/Shared/Views/Errors/NotFound.cshtml")
        };
    }

    /// <summary>
    /// Step 1 of <see cref="Error"/> — reads the exception context that
    /// <c>GlobalExceptionMiddleware</c> published into <c>HttpContext.Items</c>
    /// before triggering the pipeline re-execution. Each value falls back to a
    /// safe default when the item is missing (which would indicate the middleware
    /// did not run — a configuration error, not a runtime case).
    /// </summary>
    /// <returns>
    /// A tuple of (<c>StatusCode</c>, <c>ShowDetail</c>, <c>CorrelationId</c>,
    /// <c>Exception</c>) carrying the middleware-published diagnostic context.
    /// </returns>
    private (int StatusCode, bool ShowDetail, string? CorrelationId, Exception? Exception) ExtractErrorContext()
    {
        var statusCode = HttpContext.Items[ErrorItemKeys.StatusCode] as int? ?? 500;
        var showDetail = HttpContext.Items[ErrorItemKeys.IsDevelopment] as bool? ?? false;
        var correlationId = HttpContext.Items[ErrorItemKeys.CorrelationId] as string;
        var exception = HttpContext.Items[ErrorItemKeys.Exception] as Exception;

        return (statusCode, showDetail, correlationId, exception);
    }

    /// <summary>
    /// Step 2 of <see cref="Error"/> — builds the error view model. Applies the
    /// development-vs-production detail policy here, in one place:
    /// <list type="bullet">
    ///   <item><b>Development</b> (<c>ShowDetail = true</c>): exception message is
    ///   surfaced to help developers diagnose.</item>
    ///   <item><b>Production</b> (<c>ShowDetail = false</c>): exception message is
    ///   suppressed; only the correlation ID is shown so the user can report it and
    ///   an operator can trace the full log context.</item>
    /// </list>
    /// This is the only branch in the <see cref="Error"/> pipeline. The orchestrator
    /// sees sequential steps; the policy lives here.
    /// </summary>
    /// <param name="statusCode">The HTTP status code from the context.</param>
    /// <param name="showDetail">Whether to expose the exception message (dev only).</param>
    /// <param name="correlationId">The request's correlation ID, shown to the user.</param>
    /// <param name="exception">The caught exception, or null if unavailable.</param>
    /// <returns>The error view model.</returns>
    private static ErrorViewModel BuildErrorViewModel(
        int statusCode,
        bool showDetail,
        string? correlationId,
        Exception? exception)
    {
        return new ErrorViewModel
        {
            StatusCode = statusCode,
            Title = ReasonPhrases(statusCode),
            Detail = showDetail ? exception?.Message : null,
            CorrelationId = correlationId,
            ShowDetail = showDetail
        };
    }

    /// <summary>
    /// Step 3 of <see cref="Error"/> — renders the error view from the shared
    /// error views folder. The path is explicit (not resolved by the expander)
    /// because error views live under <c>Shared/Views/Errors/</c> cross-feature,
    /// not under any single feature's workflow folder.
    /// </summary>
    /// <param name="model">The error view model built in step 2.</param>
    /// <returns>The error view.</returns>
    private IActionResult RenderErrorView(ErrorViewModel model)
        => View("~/Shared/Views/Errors/Error.cshtml", model);

    /// <summary>
    /// Maps a status code to its human-readable reason phrase. Used only as the
    /// view-model <c>Title</c> — the canonical reason phrase lives on the response
    /// status line, set by <c>ApplyResponseStatusCode</c>.
    /// </summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <returns>A short reason phrase for display.</returns>
    private static string ReasonPhrases(int statusCode) => statusCode switch
    {
        400 => "Bad request",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        _ => "An error occurred"
    };
}