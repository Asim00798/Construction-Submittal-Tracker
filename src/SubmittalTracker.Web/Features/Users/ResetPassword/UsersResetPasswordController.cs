using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Web.Features.Users.ResetPassword.ViewModels;

namespace SubmittalTracker.Web.Features.Users.ResetPassword;

[Authorize(Policy = "Admin")]
public sealed class UsersResetPasswordController : Controller
{
    private readonly IUserQueryService _read;
    private readonly IUserSessionManager _sessions;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersResetPasswordController(
        IUserQueryService read,
        IUserSessionManager sessions,
        UserManager<ApplicationUser> userManager)
    {
        _read = read;
        _sessions = sessions;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken ct)
        => await RenderResetPasswordAsync(id, null, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        Guid id, UserResetPasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderResetPasswordAsync(id, model, ct);

        var appUser = await _userManager.FindByIdAsync(id.ToString());
        if (appUser is null) return NotFound();

        var token = await _userManager.GeneratePasswordResetTokenAsync(appUser);
        var result = await _userManager.ResetPasswordAsync(appUser, token, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return await RenderResetPasswordAsync(id, model, ct);
        }

        // Rotate the security stamp so any active session fails validation on its
        // next request (within the configured validation interval).
        await _sessions.InvalidateAllAsync(id, ct);

        TempData["Success"] = $"Password reset for '{model.DisplayName}'.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> RenderResetPasswordAsync(
        Guid id, UserResetPasswordViewModel? model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var vm = model ?? new UserResetPasswordViewModel();
        vm.UserId = dto.UserId;
        vm.DisplayName = dto.DisplayName;
        vm.Email = dto.Email;
        return View("ResetPassword", vm);
    }
}