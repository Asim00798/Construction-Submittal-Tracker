using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Web.Features.SpecSections.Details.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Details;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsDetailsController : Controller
{
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsDetailsController(ISpecSectionQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the spec section, or short-circuit to NotFound.
        var (spec, notFound) = await ResolveSpecSectionAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the details view.
        return RenderDetailsView(spec!);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Details — resolves the spec section by ID.
    /// </summary>
    private async Task<(SpecSectionDetailsDto? Spec, IActionResult? NotFound)> ResolveSpecSectionAsync(
        Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        return dto is null
            ? (null, NotFound())
            : (dto, null);
    }

    /// <summary>
    /// Step 2 of GET Details — maps the DTO to the display view model via the
    /// static <c>From</c> factory, then renders the view.
    /// </summary>
    private IActionResult RenderDetailsView(SpecSectionDetailsDto spec)
        => View(SpecSectionDetailsViewModel.From(spec));
}