using Serilog.Context;
using SubmittalTracker.Application.Shared.Constants;

namespace SubmittalTracker.Web.Middleware;

/// <summary>
/// Ensures every request carries a correlation ID. Order: this middleware must
/// run early (before Serilog request logging and authentication) so the
/// correlation scope is active for the entire downstream request.
/// <para>
/// Behavior:
/// <list type="bullet">
///   <item>Reads <c>X-Correlation-ID</c> from the request.</item>
///   <item>Accepts it only if non-empty, ≤128 chars, and alphanumeric/-_./</item>
///   <item>Otherwise, generates a new GUID.</item>
///   <item>Stores in <c>HttpContext.Items</c>, echoes in the response header,
///   and pushes onto the Serilog log context for all downstream logs.</item>
/// </list>
/// </para>
/// </summary>
public sealed class CorrelationIdMiddleware
{
    private const string HeaderName = "X-Correlation-ID";
    private const int MaxCorrelationIdLength = 128;

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Resolve(context);

        context.Items[ContextKeys.CorrelationId] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using (LogContext.PushProperty(ContextKeys.CorrelationId, correlationId))
        {
            await _next(context);
        }
    }

    private static string Resolve(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(incoming)
            || incoming.Length > MaxCorrelationIdLength
            || !incoming.All(IsSafeChar))
        {
            return Guid.NewGuid().ToString();
        }

        return incoming;
    }

    private static bool IsSafeChar(char c) =>
        char.IsLetterOrDigit(c) || c is '-' or '_' or '.';
}