using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Web.Features.Account.ChangePassword.ViewModels;

namespace SubmittalTracker.Web.Features.Account.ChangePassword;

public sealed class AccountChangePasswordController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountChangePasswordController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    [Route("account/change-password")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("account/change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        // Refresh the cookie so subsequent requests carry the new security stamp.
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Password changed.";
        return RedirectToAction("Index", "Dashboard");
    }
}