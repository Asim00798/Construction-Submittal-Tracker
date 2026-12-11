using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Features.Companies.Archive.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Companies.Archive;

[Authorize(Policy = "Admin")]
public sealed class CompaniesArchiveController : Controller
{
    private readonly ICompaniesService _write;
    private readonly ICompanyQueryService _read;

    public CompaniesArchiveController(ICompaniesService write, ICompanyQueryService read)
    {
        _write = write;
        _read = read;
    }

    // ── GET: render archive/reactivate confirmation ─────────────────

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the company, or short-circuit to NotFound.
        var (company, notFound) = await ResolveCompanyAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the confirmation form.
        return RenderArchiveConfirmation(company!);
    }

    // ── POST: archive ───────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the archive.
        await PerformArchiveAsync(id, ct);

        // Step 2 — Confirm and redirect.
        return RedirectToCompanyDetailsWithSuccess(id, "Company archived.");
    }

    // ── POST: reactivate ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the reactivate.
        await PerformReactivateAsync(id, ct);

        // Step 2 — Confirm and redirect.
        return RedirectToCompanyDetailsWithSuccess(id, "Company reactivated.");
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null on success (pipeline continues)
    // or a non-null IActionResult on failure (pipeline short-circuits). Decision
    // logic for *why* a step failed lives inside the helper that owns the check.

    /// <summary>
    /// Step 1 of GET Archive — resolves the company by ID. When not found, returns
    /// a <see cref="NotFoundResult"/> so the caller can short-circuit before
    /// attempting to render an archive confirmation for a non-existent company.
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
    /// Step 2 of GET Archive — renders the archive/reactivate confirmation view.
    /// The view model's <c>IsArchive</c> flag drives whether the confirmation
    /// buttons read "Archive" (company currently Active) or "Reactivate" (company
    /// currently Archived). Both flows share the same view.
    /// </summary>
    /// <param name="company">The resolved company from step 1 (non-null).</param>
    /// <returns>The archive confirmation view.</returns>
    private IActionResult RenderArchiveConfirmation(CompanyDetailsDto company)
    {
        var isArchive = company.Status == CompanyStatus.Active;
        return View(new CompanyArchiveViewModel
        {
            CompanyId = company.CompanyId,
            Name = company.Name,
            IsArchive = isArchive,
            Breadcrumbs = BuildArchiveBreadcrumbs(company, isArchive)
        });
    }

    /// <summary>
    /// Builds the breadcrumb trail for the archive confirmation page:
    /// Companies → {company name} → Archive/Reactivate.
    /// </summary>
    /// <param name="company">The company being archived or reactivated.</param>
    /// <param name="isArchive">True when rendering the Archive confirmation, false for Reactivate.</param>
    /// <returns>The ordered breadcrumb items.</returns>
    private static IReadOnlyList<BreadcrumbItem> BuildArchiveBreadcrumbs(
        CompanyDetailsDto company,
        bool isArchive)
    {
        return new[]
        {
            BreadcrumbItem.Link("Companies", "/Companies"),
            BreadcrumbItem.Link(company.Name, $"/Companies/Details/{company.CompanyId}"),
            BreadcrumbItem.Current(isArchive ? "Archive" : "Reactivate")
        };
    }

    /// <summary>
    /// Step 1 of POST Archive — delegates the archive mutation to the Application
    /// service, which enforces CROSS-007 (no Active submittal references the company)
    /// and fires the state transition via the domain.
    /// </summary>
    /// <param name="id">The company ID to archive.</param>
    /// <param name="ct">Cancellation token.</param>
    private Task PerformArchiveAsync(Guid id, CancellationToken ct)
        => _write.ArchiveAsync(id, ct);

    /// <summary>
    /// Step 1 of POST Reactivate — delegates the reactivate mutation to the
    /// Application service. <b>Restored from the pre-migration CompaniesController</b>;
    /// it was dropped during the workflow split, leaving the view's Reactivate
    /// button targeting a non-existent action.
    /// </summary>
    /// <param name="id">The company ID to reactivate.</param>
    /// <param name="ct">Cancellation token.</param>
    private Task PerformReactivateAsync(Guid id, CancellationToken ct)
        => _write.ReactivateAsync(id, ct);

    /// <summary>
    /// Step 2 of POST Archive/Reactivate — sets the success flash message and
    /// redirects to the company's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>CompaniesDetailsController</c>, not
    /// this archive controller. The explicit controller name is required after
    /// the workflow split (Track A fix).
    /// </para>
    /// </summary>
    /// <param name="id">The company ID to redirect to.</param>
    /// <param name="successMessage">The flash message shown on the destination page.</param>
    /// <returns>A redirect to <c>CompaniesDetails.Details</c> for the affected company.</returns>
    private IActionResult RedirectToCompanyDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "CompaniesDetails", new { id });
    }
}