using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Web.Middleware;
using SubmittalTracker.Web.Shared.ViewModels.Feedback;

namespace SubmittalTracker.Web.Features.Home.Controllers;

public sealed class HomeErrorController : Controller
{
    /// <summary>
    /// Re-execution target for <c>UseStatusCodePagesWithReExecute</c>. Dispatches on
    /// the code passed in the query string. 403 renders the AccessDenied view;
    /// everything else renders NotFound.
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
                => View("~/Shared/Views/AccessDenied.cshtml"),
            _ => View("~/Shared/Views/NotFound.cshtml")
        };
    }

    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        var statusCode = HttpContext.Items[ErrorItemKeys.StatusCode] as int? ?? 500;
        var showDetail = HttpContext.Items[ErrorItemKeys.IsDevelopment] as bool? ?? false;
        var correlationId = HttpContext.Items[ErrorItemKeys.CorrelationId] as string;
        var exception = HttpContext.Items[ErrorItemKeys.Exception] as Exception;

        return View(new ErrorViewModel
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