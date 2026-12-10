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
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;

        return code switch
        {
            StatusCodes.Status403Forbidden
                => View("~/Shared/Views/Errors/AccessDenied.cshtml"),
            _ => View("~/Shared/Views/Errors/NotFound.cshtml")
        };
    }

    /// <summary>
    /// Re-execution target for <see cref="Middleware.GlobalExceptionMiddleware"/>.
    /// Renders the error view with the exception context stored by the middleware.
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        var statusCode = HttpContext.Items[ErrorItemKeys.StatusCode] as int? ?? 500;
        var showDetail = HttpContext.Items[ErrorItemKeys.IsDevelopment] as bool? ?? false;
        var correlationId = HttpContext.Items[ErrorItemKeys.CorrelationId] as string;
        var exception = HttpContext.Items[ErrorItemKeys.Exception] as Exception;

        return View("~/Shared/Views/Errors/Error.cshtml", new ErrorViewModel
        {
            StatusCode = statusCode,
            Title = ReasonPhrases(statusCode),
            Detail = showDetail ? exception?.Message : null,
            CorrelationId = correlationId,
            ShowDetail = showDetail
        });
    }

    private static string ReasonPhrases(int statusCode) => statusCode switch
    {
        400 => "Bad request",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        _ => "An error occurred"
    };
}