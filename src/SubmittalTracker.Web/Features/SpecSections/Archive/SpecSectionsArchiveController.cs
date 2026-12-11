using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Features.SpecSections.Archive.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.SpecSections.Archive;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsArchiveController : Controller
{
    private readonly ISpecSectionsService _write;
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsArchiveController(ISpecSectionsService write, ISpecSectionQueryService read)
    {
        _write = write;
        _read = read;
    }

    // ── GET: render archive/reactivate confirmation ─────────────────

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the spec section, or short-circuit to NotFound.
        var (spec, notFound) = await ResolveSpecSectionAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the archive/reactivate confirmation view.
        return RenderArchiveConfirmation(spec!);
    }

    // ── POST: archive ───────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the archive.
        await PerformArchiveAsync(id, ct);

        // Step 2 — Confirm and redirect to the spec section's detail page.
        return RedirectToSpecSectionDetailsWithSuccess(id, "Spec section archived.");
    }

    // ── POST: reactivate ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the reactivate.
        await PerformReactivateAsync(id, ct);

        // Step 2 — Confirm and redirect to the spec section's detail page.
        return RedirectToSpecSectionDetailsWithSuccess(id, "Spec section reactivated.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Archive — resolves the spec section by ID, or returns a
    /// NotFound result to short-circuit the pipeline.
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
    /// Step 2 of GET Archive — renders the archive/reactivate confirmation view.
    /// The view model's <c>IsArchive</c> flag drives which confirmation is shown.
    /// </summary>
    private IActionResult RenderArchiveConfirmation(SpecSectionDetailsDto spec)
    {
        var isArchive = spec.Status == SpecSectionStatus.Active;
        return View(new SpecSectionArchiveViewModel
        {
            SpecSectionId = spec.SpecSectionId,
            Code = spec.Code,
            Title = spec.Title,
            IsArchive = isArchive,
            Breadcrumbs = BuildArchiveBreadcrumbs(spec, isArchive)
        });
    }

    /// <summary>
    /// Builds the breadcrumb trail: Spec sections → {code - title} → Archive/Reactivate.
    /// </summary>
    private static IReadOnlyList<BreadcrumbItem> BuildArchiveBreadcrumbs(
        SpecSectionDetailsDto spec, bool isArchive)
    {
        return new[]
        {
            BreadcrumbItem.Link("Spec sections", "/SpecSections"),
            BreadcrumbItem.Link($"{spec.Code} - {spec.Title}", $"/SpecSections/Details/{spec.SpecSectionId}"),
            BreadcrumbItem.Current(isArchive ? "Archive" : "Reactivate")
        };
    }

    /// <summary>
    /// Step 1 of POST Archive — delegates to the Application service, which
    /// enforces <c>EnsureInRole(SystemAdministrator)</c> and the state transition
    /// (Active → Archived).
    /// </summary>
    private Task PerformArchiveAsync(Guid id, CancellationToken ct)
        => _write.ArchiveAsync(id, ct);

    /// <summary>
    /// Step 1 of POST Reactivate — delegates to the Application service, which
    /// enforces <c>EnsureInRole(SystemAdministrator)</c> and the state transition
    /// (Archived → Active).
    /// </summary>
    private Task PerformReactivateAsync(Guid id, CancellationToken ct)
        => _write.ReactivateAsync(id, ct);

    /// <summary>
    /// Step 2 of POST Archive/Reactivate — sets the success flash message and
    /// redirects to the spec section's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>SpecSectionsDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToSpecSectionDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SpecSectionsDetails", new { id });
    }
}