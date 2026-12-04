using Serilog;
using Serilog.AspNetCore;
using Serilog.Context;
using SubmittalTracker.Application.Shared.Constants;
using System.Security.Claims;

namespace SubmittalTracker.Web.Middleware;

/// <summary>
/// Pushes the authenticated user's ID into the Serilog log context and the
/// Serilog diagnostic context after authentication has run. This makes UserId
/// available on:
/// <list type="bullet">
///   <item>All downstream logs within the request (LogContext scope).</item>
///   <item>The HTTP request completion log emitted by UseSerilogRequestLogging
///   (DiagnosticContext.Set).</item>
/// </list>
/// <para>
/// Must run <b>after</b> <c>UseAuthentication()</c> (which populates <c>HttpContext.User</c>)
/// and <b>before</b> authorization so the user's ID is available throughout the
/// rest of the pipeline.
/// </para>
/// </summary>
public sealed class UserContextEnrichmentMiddleware
{
    private readonly RequestDelegate _next;

    public UserContextEnrichmentMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";

        using (LogContext.PushProperty(ContextKeys.UserId, userId))
        {
            var diagnosticContext = context.RequestServices.GetService<IDiagnosticContext>();
            diagnosticContext?.Set(ContextKeys.UserId, userId);

            await _next(context);
        }
    }
}