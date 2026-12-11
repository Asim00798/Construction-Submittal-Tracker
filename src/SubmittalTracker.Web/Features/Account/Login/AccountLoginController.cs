using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Infrastructure.Security.CookieAuthentication.Services;
using SubmittalTracker.Web.Features.Account.Login.ViewModels;

namespace SubmittalTracker.Web.Features.Account.Login;

public sealed class AccountLoginController : Controller
{
    private readonly CookieAuthenticationService _auth;

    public AccountLoginController(CookieAuthenticationService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [Route("account/login")]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // Step 1 — Redirect already-authenticated users away from the login page.
        if (RejectAlreadyAuthenticated(returnUrl) is { } authenticatedRedirect) return authenticatedRedirect;

        // Step 2 — Render the login form.
        return RenderLoginForm(returnUrl);
    }

    [AllowAnonymous]
    [Route("account/login")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Attempt sign-in and produce the terminal outcome.
        return await AttemptSignInAsync(model, ct);
    }

    [HttpPost]
    [Route("account/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // Step 1 — Sign the user out.
        await SignOutAsync();

        // Step 2 — Redirect to the login page.
        return RedirectToLoginPage();
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null when the step succeeded and the
    // pipeline should continue, or a non-null IActionResult when the step produced
    // a terminal outcome. The orchestrator above sequences steps and short-circuits
    // on the first non-null return. Decision logic — *why* a step failed, *what* to
    // render — lives inside the helper that owns it.

    /// <summary>
    /// Step 1 of GET Login — redirects already-authenticated users away from the
    /// login page. Honoring <paramref name="returnUrl"/> means a user whose cookie
    /// expired on a deep link is sent back to the page they originally requested,
    /// rather than always landing on the dashboard.
    /// </summary>
    /// <param name="returnUrl">The URL the user was trying to reach before authentication.</param>
    /// <returns>
    /// A redirect to <paramref name="returnUrl"/> (or the dashboard) when the caller
    /// is already authenticated, or <c>null</c> when the caller is anonymous and the
    /// pipeline should continue to form rendering.
    /// </returns>
    private IActionResult? RejectAlreadyAuthenticated(string? returnUrl)
        => User.Identity?.IsAuthenticated == true ? RedirectToLocal(returnUrl) : null;

    /// <summary>
    /// Step 2 of GET Login — renders the empty login form pre-populated with the
    /// <paramref name="returnUrl"/> so the POST can send the user back to the page
    /// they wanted after successful authentication.
    /// </summary>
    /// <param name="returnUrl">The URL captured from the query string, or null.</param>
    /// <returns>The login form view.</returns>
    private IActionResult RenderLoginForm(string? returnUrl)
        => View(new LoginViewModel { ReturnUrl = returnUrl });

    /// <summary>
    /// Step 1 of POST Login — re-renders the form with the current model when MVC's
    /// format validation (DataAnnotations on <see cref="LoginViewModel"/>) fails.
    /// Model-state errors are already populated by the framework, so the view's
    /// validation summary displays them without further plumbing.
    /// </summary>
    /// <param name="model">The bound form model.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> re-rendering the form with validation errors, or
    /// <c>null</c> when the model is valid and the pipeline should continue.
    /// </returns>
    private IActionResult? RejectInvalidModelState(LoginViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Login — attempts sign-in and produces the terminal outcome.
    /// On success, redirects to the local <c>returnUrl</c> (or the dashboard). On
    /// failure, adds a generic error and re-renders the form.
    /// <para>
    /// Every failure type — invalid credentials, lockout, deactivated account —
    /// surfaces the same "Invalid email or password" message. This is deliberate:
    /// differentiating them would allow user enumeration (attacker could tell whether
    /// an email exists by observing which error appears). The specific failure reason
    /// is logged inside <c>CookieAuthenticationService.SignInAsync</c> at Warning
    /// level for operational diagnosis.
    /// </para>
    /// <para>
    /// Failed attempts are counted by Identity's lockout mechanism (5 failures →
    /// 15-minute lockout, per <c>IdentityExtensions</c> configuration). This is the
    /// brute-force mitigation — no additional rate limiter is needed on this action.
    /// </para>
    /// </summary>
    /// <param name="model">The bound form model containing email, password, and RememberMe.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A redirect on success, or a view re-render with an error on failure.
    /// This is the terminal step of the sign-in pipeline — always returns non-null.
    /// </returns>
    private async Task<IActionResult> AttemptSignInAsync(LoginViewModel model, CancellationToken ct)
    {
        var result = await _auth.SignInAsync(model.Email, model.Password, model.RememberMe, ct);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        return RedirectToLocal(model.ReturnUrl);
    }

    /// <summary>
    /// Step 1 of Logout — signs the caller out of their authentication cookie.
    /// Uses the concrete <see cref="CookieAuthenticationService"/> because sign-out
    /// needs the framework's <c>SignInManager</c>, which is a Web/Identity concern
    /// rather than an Application-layer contract. See the prior layering discussion
    /// (M1) — this is a documented exception to Presentation → Application.
    /// </summary>
    private Task SignOutAsync() => _auth.SignOutAsync();

    /// <summary>
    /// Step 2 of Logout — redirects to the login page. Terminal step of the logout
    /// pipeline; always returns non-null.
    /// </summary>
    private IActionResult RedirectToLoginPage() => RedirectToAction(nameof(Login));

    /// <summary>
    /// Redirects to <paramref name="returnUrl"/> when it is a local URL (open-redirect
    /// prevention), or to the dashboard when no safe target is available.
    /// <para>
    /// <see cref="IUrlHelper.IsLocalUrl"/> rejects absolute URLs, protocol-relative
    /// URLs (<c>//evil.example</c>), and any URL that would leave the application's
    /// origin. This is the single place in the login flow where a user-supplied URL
    /// is trusted, and it is validated against the strictest check available.
    /// </para>
    /// </summary>
    /// <param name="returnUrl">The user-supplied return URL (from query string or form).</param>
    /// <returns>A redirect to <paramref name="returnUrl"/> if it is local, or to the dashboard.</returns>
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Dashboard");
    }
}