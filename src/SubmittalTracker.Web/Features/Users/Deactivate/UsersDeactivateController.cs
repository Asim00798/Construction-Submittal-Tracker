using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Web.Features.Users.Deactivate.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Users.Deactivate;

[Authorize(Policy = "Admin")]
public sealed class UsersDeactivateController : Controller
{
    private readonly IUsersService _write;
    private readonly IUserQueryService _read;

    public UsersDeactivateController(IUsersService write, IUserQueryService read)
    {
        _write = write;
        _read = read;
    }

    // ── GET: render deactivate confirmation ────────────────────────

    [HttpGet]
    [ActionName("Deactivate")]
    public async Task<IActionResult> GetDeactivate(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the user, or short-circuit to NotFound.
        var (user, notFound) = await ResolveUserAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the deactivate confirmation view.
        return RenderDeactivateConfirmation(user!);
    }

    // ── POST: deactivate ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the deactivation.
        await PerformDeactivateAsync(id, ct);

        // Step 2 — Confirm and redirect to the user's detail page.
        return RedirectToUserDetailsWithSuccess(id, "User deactivated.");
    }

    // ── POST: reactivate ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the reactivation.
        await PerformReactivateAsync(id, ct);

        // Step 2 — Confirm and redirect to the user's detail page.
        return RedirectToUserDetailsWithSuccess(id, "User reactivated.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Deactivate — resolves the user by ID.
    /// </summary>
    private async Task<(UserDetailsDto? User, IActionResult? NotFound)> ResolveUserAsync(
        Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        return dto is null ? (null, NotFound()) : (dto, null);
    }

    /// <summary>
    /// Step 2 of GET Deactivate — renders the deactivate confirmation view.
    /// </summary>
    private IActionResult RenderDeactivateConfirmation(UserDetailsDto user)
    {
        return View(new UserDeactivateViewModel
        {
            UserId = user.UserId,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Users", "/Users"),
                BreadcrumbItem.Link(user.DisplayName, $"/Users/Details/{user.UserId}"),
                BreadcrumbItem.Current("Deactivate")
            }
        });
    }

    /// <summary>
    /// Step 1 of POST Deactivate — delegates to the Application service, which
    /// enforces <c>EnsureInRole(SystemAdministrator)</c>, CROSS-008 (user cannot
    /// be deactivated while assigned as reviewer on any UnderReview submittal),
    /// then invalidates the user's sessions out-of-transaction.
    /// </summary>
    private Task PerformDeactivateAsync(Guid id, CancellationToken ct)
        => _write.DeactivateAsync(id, ct);

    /// <summary>
    /// Step 1 of POST Reactivate — delegates to the Application service.
    /// </summary>
    private Task PerformReactivateAsync(Guid id, CancellationToken ct)
        => _write.ReactivateAsync(id, ct);

    /// <summary>
    /// Step 2 of POST Deactivate/Reactivate — sets the success flash message and
    /// redirects to the user's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>UsersDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToUserDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "UsersDetails", new { id });
    }
}