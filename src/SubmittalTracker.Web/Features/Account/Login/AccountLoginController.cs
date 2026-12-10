using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Infrastructure.Security.CookieAuthentication.Services;
using SubmittalTracker.Web.Features.Account.Login.ViewModels;

namespace SubmittalTracker.Web.Features.Account.Login;

public sealed class AccountLoginController : Controller
{
    private readonly CookieAuthenticationService _auth;

    public AccountLoginController(
        CookieAuthenticationService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [Route("account/login")]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [Route("account/login")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _auth.SignInAsync(model.Email, model.Password, model.RememberMe, ct);

        if (result.Succeeded)
            return RedirectToLocal(model.ReturnUrl);

        // Generic message for every failure — no user enumeration.
        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
    }

    [HttpPost]
    [Route("account/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _auth.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    //--------------------Helpers--------------------//

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Dashboard");
    }
}