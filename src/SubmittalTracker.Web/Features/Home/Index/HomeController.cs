using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Web.Middleware;
using SubmittalTracker.Web.Shared.ViewModels.Feedback;

namespace SubmittalTracker.Web.Features.Home.Index;

public sealed class HomeController : Controller
{
    // ── Index ───────────────────────────────────────────────────────

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index()
    {
        if (BuildAuthenticatedRedirect() is { } dashboardRedirect) return dashboardRedirect;
        return BuildAnonymousRedirect();
    }

    // ── Status: routing-level 404 / AccessDenied re-execution target ─

    /// <summary>
    /// Re-execution target for <c>UseStatusCodePagesWithReExecute</c>. Renders the
    /// 403 view for authorization failures; the 404 view for everything else.
    /// Lives on <c>HomeController</c> so the conventional route resolves it
    /// through the same mechanism that makes <c>Index</c> resolve at <c>/</c>.
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Status(int code = 0)
    {
        // AccessDeniedPath = "/home/status" (no query string) → code arrives as 0.
        // UseStatusCodePagesWithReExecute passes ?code={0} → code arrives as 404/500/etc.
        if (code == 0) code = StatusCodes.Status403Forbidden;

        ApplyResponseStatusCode(code);
        return RenderStatusCodeView(code);
    }

    // ── Error: exception re-execution target ────────────────────────

    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        var (statusCode, showDetail, correlationId, exception) = ExtractErrorContext();
        var model = BuildErrorViewModel(statusCode, showDetail, correlationId, exception);
        return RenderErrorView(model);
    }

    // ── Index helpers ───────────────────────────────────────────────

    private IActionResult? BuildAuthenticatedRedirect()
    {
        return User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Dashboard")
            : null;
    }

    private IActionResult BuildAnonymousRedirect()
        => RedirectToAction("Login", "AccountLogin");

    // ── Status helpers ──────────────────────────────────────────────

    private void ApplyResponseStatusCode(int code) => Response.StatusCode = code;

    private IActionResult RenderStatusCodeView(int code)
    {
        return code switch
        {
            StatusCodes.Status403Forbidden
                => View("~/Shared/Views/Errors/AccessDenied.cshtml"),
            _ => View("~/Shared/Views/Errors/NotFound.cshtml")
        };
    }

    // ── Error helpers ───────────────────────────────────────────────

    private (int StatusCode, bool ShowDetail, string? CorrelationId, Exception? Exception) ExtractErrorContext()
    {
        var statusCode = HttpContext.Items[ErrorItemKeys.StatusCode] as int? ?? 500;
        var showDetail = HttpContext.Items[ErrorItemKeys.IsDevelopment] as bool? ?? false;
        var correlationId = HttpContext.Items[ErrorItemKeys.CorrelationId] as string;
        var exception = HttpContext.Items[ErrorItemKeys.Exception] as Exception;

        return (statusCode, showDetail, correlationId, exception);
    }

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

    private IActionResult RenderErrorView(ErrorViewModel model)
        => View("~/Shared/Views/Errors/Error.cshtml", model);

    private static string ReasonPhrases(int statusCode) => statusCode switch
    {
        400 => "Bad request",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        _ => "An error occurred"
    };
}