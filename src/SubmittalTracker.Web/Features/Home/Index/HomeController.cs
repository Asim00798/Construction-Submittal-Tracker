using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SubmittalTracker.Web.Features.Home.Index;

public sealed class HomeController : Controller
{

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        return RedirectToAction("Login", "Account");
    }
}