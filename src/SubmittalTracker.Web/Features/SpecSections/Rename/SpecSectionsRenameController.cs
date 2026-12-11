using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Web.Features.SpecSections.Rename.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Rename;

[Authorize(Policy = "PM")]
public sealed class SpecSectionsRenameController : Controller
{
    private readonly ISpecSectionsService _write;
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsRenameController(ISpecSectionsService write, ISpecSectionQueryService read)
    {
        _write = write;
        _read = read;
    }

    // ── GET: render the rename form ─────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Rename(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the spec section, or short-circuit to NotFound.
        var (spec, notFound) = await ResolveSpecSectionAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the rename form pre-populated with the current title.
        return RenderRenameForm(spec!);
    }

    // ── POST: persist the rename ────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(SpecSectionRenameViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Persist the title change via the Application service.
        await PerformRenameAsync(model, ct);

        // Step 3 — Confirm and redirect to the spec section's detail page.
        return RedirectToSpecSectionDetailsWithSuccess(model.SpecSectionId);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Rename — resolves the spec section by ID.
    /// <para>
    /// <b>Restored during refactor:</b> this GET action was dropped during the
    /// original controller split. The "Rename" links in the list and details views
    /// had no destination, so the workflow was unreachable — clicking "Rename"
    /// returned 404 before any form could render.
    /// </para>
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
    /// Step 2 of GET Rename — renders the rename form pre-populated with the
    /// current title. CSI code is immutable; only the title can be edited.
    /// </summary>
    private IActionResult RenderRenameForm(SpecSectionDetailsDto spec)
        => View(SpecSectionRenameViewModel.From(spec));

    /// <summary>
    /// Step 1 of POST Rename — re-renders the form with validation errors when
    /// format validation fails.
    /// </summary>
    private IActionResult? RejectInvalidModelState(SpecSectionRenameViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Rename — delegates to the Application service. The service
    /// enforces <c>EnsureInRole(SystemAdministrator)</c> (or PM depending on
    /// policy — see the note on the class-level attribute) and the
    /// <c>EnsureActive()</c> guard on the spec section.
    /// </summary>
    private Task PerformRenameAsync(SpecSectionRenameViewModel model, CancellationToken ct)
        => _write.RenameAsync(model.SpecSectionId, model.Title, ct);

    /// <summary>
    /// Step 3 of POST Rename — sets the success flash message and redirects to
    /// the spec section's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>SpecSectionsDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToSpecSectionDetailsWithSuccess(Guid id)
    {
        TempData["Success"] = "Spec section renamed.";
        return RedirectToAction("Details", "SpecSectionsDetails", new { id });
    }
}