using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Web.Features.Account.ChangePassword.ViewModels;
using SubmittalTracker.Web.Shared.Extensions;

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
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Resolve the authenticated user, or challenge.
        var (user, challenge) = await ResolveUserAsync();
        if (challenge is { } challengeResult) return challengeResult;

        // Step 3 — Attempt the password change.
        if (await AttemptPasswordChangeAsync(user!, model) is { } passwordError) return passwordError;

        // Step 4 — Refresh the sign-in cookie.
        await RefreshSignInCookieAsync(user!);

        // Step 5 — Confirm and redirect.
        return RedirectToDashboardWithSuccess();
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Each helper follows the same contract:
    //   - Returns null                → step succeeded, pipeline continues.
    //   - Returns a non-null result   → step short-circuited, return it to the client.
    //
    // The orchestrator above sequences the steps and short-circuits on the first
    // non-null return. The decision logic for *why* a step failed lives inside
    // the helper that produced the failure.

    /// <summary>
    /// Step 1 — Validates the incoming model. When validation fails, re-renders
    /// the change-password form with the current model so MVC's validation summary
    /// can display field-level errors.
    /// </summary>
    /// <param name="model">The bound form model.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> rendering the form with validation errors, or
    /// <c>null</c> when the model is valid and the pipeline should continue.
    /// </returns>
    private IActionResult? RejectInvalidModelState(ChangePasswordViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 — Resolves the currently authenticated user from the request's
    /// principal. When no user is authenticated, issues an authentication challenge
    /// so the framework's configured challenge handler redirects to login.
    /// </summary>
    /// <returns>
    /// A tuple of (<c>User</c>, <c>Challenge</c>) where exactly one is non-null:
    /// <list type="bullet">
    ///   <item><c>User</c> is set when the principal maps to a valid Identity user
    ///   — the pipeline continues.</item>
    ///   <item><c>Challenge</c> is set when no user is authenticated — the pipeline
    ///   short-circuits and returns the challenge result.</item>
    /// </list>
    /// </returns>
    private async Task<(ApplicationUser? User, IActionResult? Challenge)> ResolveUserAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        return user is null
            ? (null, Challenge())
            : (user, null);
    }

    /// <summary>
    /// Step 3 — Attempts to change the user's password using the current and new
    /// passwords from the form. When Identity rejects the change (wrong current
    /// password, policy violation, etc.), adds every Identity error to
    /// <see cref="ModelStateDictionary"/> and re-renders the form so the user sees
    /// the failure inline. When the change succeeds, returns <c>null</c> so the
    /// pipeline continues to the cookie refresh step.
    /// </summary>
    /// <param name="user">The authenticated user resolved in step 2.</param>
    /// <param name="model">The bound form model containing current and new passwords.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> with Identity errors surfaced in ModelState, or
    /// <c>null</c> when the password change succeeded and the pipeline should continue.
    /// </returns>
    private async Task<IActionResult?> AttemptPasswordChangeAsync(
        ApplicationUser user,
        ChangePasswordViewModel model)
    {
        var result = await _userManager.ChangePasswordAsync(
            user, model.CurrentPassword, model.NewPassword);

        if (result.Succeeded) return null;

        ModelState.AddIdentityErrors(result);
        return View(model);
    }

    /// <summary>
    /// Step 4 — Refreshes the authentication cookie for the given user.
    /// <para>
    /// Identity rotates the security stamp when the password changes. Without
    /// refreshing the sign-in cookie, the next request would be rejected by the
    /// security-stamp validator, forcing an unexpected logout immediately after a
    /// successful password change. Refreshing the cookie re-issues it with the new
    /// stamp so the user stays signed in.
    /// </para>
    /// </summary>
    /// <param name="user">The authenticated user whose cookie should be refreshed.</param>
    private Task RefreshSignInCookieAsync(ApplicationUser user)
        => _signInManager.RefreshSignInAsync(user);

    /// <summary>
    /// Step 5 — Sets the success flash message and redirects to the dashboard.
    /// This is the terminal step of the pipeline: it always returns a
    /// <see cref="RedirectToActionResult"/> and never short-circuits.
    /// </summary>
    /// <returns>A redirect to the dashboard after a successful password change.</returns>
    private IActionResult RedirectToDashboardWithSuccess()
    {
        TempData["Success"] = "Password changed.";
        return RedirectToAction("Index", "Dashboard");
    }
}