using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Web.Features.Users.ResetPassword.ViewModels;
using SubmittalTracker.Web.Shared.Extensions;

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

    // ── GET: render reset-password form ────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken ct)
    {
        // Step 1 — Load the target user (for DisplayName and Email in the form),
        //          or short-circuit to NotFound.
        var (user, notFound) = await ResolveUserAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the empty reset-password form.
        return RenderResetPasswordForm(user!, postedModel: null);
    }

    // ── POST: apply the password reset ─────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        Guid id, UserResetPasswordViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with validation errors.
        if (await ReRenderOnInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Resolve the target Identity user, or short-circuit to NotFound.
        var (appUser, notFound) = await ResolveIdentityUserAsync(id);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 3 — Attempt the password reset via Identity's token flow.
        var resetResult = await AttemptPasswordResetAsync(appUser!, model);

        // Step 4 — On failure, surface Identity errors and re-render the form.
        if (await ReRenderOnResetFailureAsync(id, model, resetResult, ct) is { } failureResult) return failureResult;

        // Step 5 — Invalidate the target user's other sessions (defense in depth —
        //          ResetPasswordAsync already rotated the stamp, but the explicit
        //          call documents the intent and covers any future Identity change).
        await InvalidateTargetUserSessionsAsync(id, ct);

        // Step 6 — Confirm and redirect to the user's detail page.
        return RedirectToUserDetailsWithSuccess(id, model.DisplayName);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Resolves the business User by ID, for view-model population (DisplayName,
    /// Email) and NotFound handling. Distinct from <see cref="ResolveIdentityUserAsync"/>
    /// because the reset operation itself needs the Identity principal, while the
    /// form and flash message need the business-user display fields.
    /// </summary>
    private async Task<(UserDetailsDto? User, IActionResult? NotFound)> ResolveUserAsync(
        Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        return dto is null ? (null, NotFound()) : (dto, null);
    }

    /// <summary>
    /// Renders the reset-password form. When <paramref name="postedModel"/> is
    /// provided (validation-failure re-render), it is reused so the user doesn't
    /// have to retype the password field; otherwise a fresh model is created for
    /// the initial GET.
    /// <para>
    /// In both cases, <c>UserId</c>, <c>DisplayName</c>, and <c>Email</c> are
    /// populated from the resolved DB user (not the posted values) so a tampered
    /// form cannot forge the target user's identity.
    /// </para>
    /// </summary>
    private IActionResult RenderResetPasswordForm(UserDetailsDto user, UserResetPasswordViewModel? postedModel)
    {
        var vm = postedModel ?? new UserResetPasswordViewModel();
        vm.UserId = user.UserId;
        vm.DisplayName = user.DisplayName;
        vm.Email = user.Email;
        return View("ResetPassword", vm);
    }

    /// <summary>
    /// Step 1 of POST ResetPassword — re-renders the form with validation errors
    /// when format validation fails.
    /// </summary>
    private async Task<IActionResult?> ReRenderOnInvalidModelStateAsync(
        Guid id, UserResetPasswordViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        var (user, notFound) = await ResolveUserAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        return RenderResetPasswordForm(user!, model);
    }

    /// <summary>
    /// Step 2 of POST ResetPassword — resolves the Identity user by ID.
    /// </summary>
    private async Task<(ApplicationUser? User, IActionResult? NotFound)> ResolveIdentityUserAsync(Guid id)
    {
        var appUser = await _userManager.FindByIdAsync(id.ToString());
        return appUser is null ? (null, NotFound()) : (appUser, null);
    }

    /// <summary>
    /// Step 3 of POST ResetPassword — generates a password-reset token and applies
    /// it via Identity. Returns the <see cref="IdentityResult"/> so the caller can
    /// branch on failure without the controller knowing which specific Identity
    /// error occurred.
    /// </summary>
    private async Task<IdentityResult> AttemptPasswordResetAsync(
        ApplicationUser appUser, UserResetPasswordViewModel model)
    {
        var token = await _userManager.GeneratePasswordResetTokenAsync(appUser);
        return await _userManager.ResetPasswordAsync(appUser, token, model.NewPassword);
    }

    /// <summary>
    /// Step 4 of POST ResetPassword — on Identity failure, maps the errors into
    /// ModelState and re-renders the form so the admin sees why (password policy,
    /// token expired, etc.).
    /// </summary>
    private async Task<IActionResult?> ReRenderOnResetFailureAsync(
        Guid id, UserResetPasswordViewModel model, IdentityResult resetResult, CancellationToken ct)
    {
        if (resetResult.Succeeded) return null;

        ModelState.AddIdentityErrors(resetResult);

        var (user, notFound) = await ResolveUserAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        return RenderResetPasswordForm(user!, model);
    }

    /// <summary>
    /// Step 5 of POST ResetPassword — invalidates the target user's other sessions
    /// via <see cref="IUserSessionManager.InvalidateAllAsync"/>. Rotates the security
    /// stamp so existing cookies fail validation on their next request.
    /// </summary>
    private Task InvalidateTargetUserSessionsAsync(Guid userId, CancellationToken ct)
        => _sessions.InvalidateAllAsync(userId, ct);

    /// <summary>
    /// Step 6 of POST ResetPassword — sets the success flash message and redirects
    /// to the user's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>UsersDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToUserDetailsWithSuccess(Guid id, string displayName)
    {
        TempData["Success"] = $"Password reset for '{displayName}'.";
        return RedirectToAction("Details", "UsersDetails", new { id });
    }
}