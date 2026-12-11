using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Web.Features.SpecSections.Create.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Create;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsCreateController : Controller
{
    private readonly ISpecSectionsService _write;

    public SpecSectionsCreateController(ISpecSectionsService write)
    {
        _write = write;
    }

    [HttpGet]
    public IActionResult Create()
        => RenderCreateForm(new SpecSectionCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecSectionCreateViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Create the spec section via the Application service.
        var result = await CreateSpecSectionAsync(model, ct);

        // Step 3 — Confirm and redirect to the new spec section's detail page.
        return RedirectToSpecSectionDetailsWithSuccess(result, model.Code);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Renders the empty create form.
    /// </summary>
    private IActionResult RenderCreateForm(SpecSectionCreateViewModel model)
        => View(model);

    /// <summary>
    /// Step 1 of POST Create — re-renders the form when format validation fails.
    /// </summary>
    private IActionResult? RejectInvalidModelState(SpecSectionCreateViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Create — delegates to the Application service. The service
    /// enforces <c>EnsureInRole(SystemAdministrator)</c>, validates the CSI code
    /// format via the <c>SpecSectionCode</c> value object, and enforces
    /// tenant-wide code uniqueness.
    /// </summary>
    private Task<CreateSpecSectionResult> CreateSpecSectionAsync(
        SpecSectionCreateViewModel model, CancellationToken ct)
    {
        return _write.CreateAsync(new CreateSpecSectionRequest
        {
            Code = model.Code,
            Title = model.Title
        }, ct);
    }

    /// <summary>
    /// Step 3 of POST Create — sets the success flash message and redirects to
    /// the new spec section's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>SpecSectionsDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToSpecSectionDetailsWithSuccess(
        CreateSpecSectionResult result, string code)
    {
        TempData["Success"] = $"Spec section '{code}' created.";
        return RedirectToAction("Details", "SpecSectionsDetails", new { id = result.SpecSectionId });
    }
}