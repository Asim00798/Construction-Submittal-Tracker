using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Web.Middleware;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Home.Controllers;

public sealed class HomeController : Controller
{
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Status(int code)
    {
        // Re-execution target for UseStatusCodePagesWithReExecute. Dispatches on
        // the code passed in the query string. Both views have their own
        // [AllowAnonymous] controllers rendering them for direct navigation; this
        // action exists only to route re-execution to the right view.
        Response.StatusCode = code;

        return code switch
        {
            StatusCodes.Status403Forbidden
                => View("~/Features/Account/Views/AccessDenied.cshtml"),
            _ => View("~/Features/Home/Views/NotFound.cshtml")
        };
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        return RedirectToAction("Login", "Account");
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

    [AllowAnonymous]
    [HttpGet]
    [ActionName("NotFound")]
    public IActionResult PageNotFound() => View();

    private static string ReasonPhrases(int statusCode) => statusCode switch
    {
        400 => "Bad request",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        _ => "An error occurred"
    };
}