using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SubmittalTracker.Web.Features.Home.Index;

public sealed class HomeController : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index()
    {
        // Step 1 — Route already-authenticated users to their dashboard.
        if (BuildAuthenticatedRedirect() is { } dashboardRedirect) return dashboardRedirect;

        // Step 2 — Route anonymous users to the login page.
        return BuildAnonymousRedirect();
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null on success (pipeline continues)
    // or a non-null IActionResult on a terminal outcome (pipeline short-circuits).
    // This action has two possible terminal outcomes, both are redirects — there
    // is no view rendered by HomeController.Index, ever.

    /// <summary>
    /// Step 1 of GET Index — produces a redirect to the dashboard when the caller is
    /// already authenticated, or <c>null</c> when the caller is anonymous and the
    /// pipeline should continue to the login redirect in step 2.
    /// </summary>
    /// <returns>
    /// A redirect to <c>DashboardController.Index</c> when authenticated, or
    /// <c>null</c> when anonymous.
    /// </returns>
    private IActionResult? BuildAuthenticatedRedirect()
    {
        return User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Dashboard")
            : null;
    }

    /// <summary>
    /// Step 2 of GET Index — produces a redirect to the login page for anonymous
    /// users.
    /// <para>
    /// <b>Fixed during refactor:</b> the target controller name was <c>"Account"</c>
    /// from before the Account feature was split into <c>AccountLoginController</c>
    /// and <c>AccountChangePasswordController</c>. With no <c>AccountController</c>
    /// in the codebase, the redirect threw at runtime. Now targets the correct
    /// controller (<c>AccountLogin</c>) — Track A fix.
    /// </para>
    /// </summary>
    /// <returns>A redirect to <c>AccountLoginController.Login</c>.</returns>
    private IActionResult BuildAnonymousRedirect()
        => RedirectToAction("Login", "AccountLogin");
}