using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Web.Features.Users.Details.ViewModels;

namespace SubmittalTracker.Web.Features.Users.Details;

[Authorize(Policy = "Admin")]
public sealed class UsersDetailsController : Controller
{
    private readonly IUserQueryService _read;

    public UsersDetailsController(IUserQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the user, or short-circuit to NotFound.
        var (user, notFound) = await ResolveUserAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the details view.
        return RenderDetailsView(user!);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Details — resolves the user by ID.
    /// </summary>
    private async Task<(UserDetailsDto? User, IActionResult? NotFound)> ResolveUserAsync(
        Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        return dto is null ? (null, NotFound()) : (dto, null);
    }

    /// <summary>
    /// Step 2 of GET Details — maps the DTO to the display view model via the
    /// static <c>From</c> factory, then renders the view.
    /// </summary>
    private IActionResult RenderDetailsView(UserDetailsDto user)
        => View(UserDetailsViewModel.From(user));
}