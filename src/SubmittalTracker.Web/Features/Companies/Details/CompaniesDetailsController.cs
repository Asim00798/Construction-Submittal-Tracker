using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;

namespace SubmittalTracker.Web.Features.Companies.Details;

[Authorize(Policy = "Admin")]
public sealed class CompaniesDetailsController : Controller
{
    private readonly ICompanyQueryService _read;

    public CompaniesDetailsController(ICompanyQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the company, or short-circuit to NotFound.
        var (company, notFound) = await ResolveCompanyAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the details view.
        return RenderDetailsView(company!);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null on success (pipeline continues)
    // or a non-null IActionResult on failure (pipeline short-circuits). Decision
    // logic for *why* a step failed lives inside the helper that owns the check.

    /// <summary>
    /// Step 1 of GET Details — resolves the company by ID. When not found, returns
    /// a <see cref="NotFoundResult"/> so the caller can short-circuit before
    /// attempting to build a view model for a non-existent company. The 404 is
    /// routed through <c>UseStatusCodePagesWithReExecute</c> to the shared
    /// NotFound view — no per-action error handling required here.
    /// </summary>
    /// <param name="id">The company ID from the route.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A tuple of (<c>Company</c>, <c>NotFound</c>) where exactly one is non-null:
    /// the resolved <see cref="CompanyDetailsDto"/> when the company exists, or a
    /// <see cref="NotFoundResult"/> when it does not.
    /// </returns>
    private async Task<(CompanyDetailsDto? Company, IActionResult? NotFound)> ResolveCompanyAsync(
        Guid id,
        CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        return dto is null
            ? (null, NotFound())
            : (dto, null);
    }

    /// <summary>
    /// Step 2 of GET Details — maps the resolved DTO to the display view model
    /// via the view model's static <c>From</c> factory, then returns the view.
    /// Formatting (TypeLabel, StatusBadge, breadcrumbs) lives in the view model,
    /// keeping the controller focused on orchestration.
    /// </summary>
    /// <param name="company">The resolved company from step 1 (non-null).</param>
    /// <returns>The company details view.</returns>
    private IActionResult RenderDetailsView(CompanyDetailsDto company)
        => View(CompanyDetailsViewModel.From(company));
}