using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Web.Features.Companies.Edit.ViewModels;

namespace SubmittalTracker.Web.Features.Companies.Edit;

[Authorize(Policy = "Admin")]
public sealed class CompaniesEditController : Controller
{
    private readonly ICompaniesService _write;
    private readonly ICompanyQueryService _read;

    public CompaniesEditController(ICompaniesService write, ICompanyQueryService read)
    {
        _write = write;
        _read = read;
    }

    // ── GET: render edit form with current values ───────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        // Step 1 — Resolve the company, or short-circuit to NotFound.
        var (company, notFound) = await ResolveCompanyAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the edit form pre-populated with current values.
        return RenderEditForm(company!);
    }

    // ── POST: persist contact updates ───────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CompanyEditViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Persist the contact update via the Application service.
        await UpdateContactAsync(model, ct);

        // Step 3 — Confirm and redirect to the updated company's detail page.
        return RedirectToCompanyDetailsWithSuccess(model.CompanyId);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null on success (pipeline continues)
    // or a non-null IActionResult on failure (pipeline short-circuits). Decision
    // logic for *why* a step failed lives inside the helper that owns the check.

    /// <summary>
    /// Step 1 of GET Edit — resolves the company by ID. When not found, returns
    /// a <see cref="NotFoundResult"/> so the caller can short-circuit before
    /// attempting to render an edit form for a non-existent company.
    /// </summary>
    /// <param name="id">The company ID from the route.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A tuple of (<c>Company</c>, <c>NotFound</c>) where exactly one is non-null.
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
    /// Step 2 of GET Edit — renders the edit form pre-populated with the company's
    /// current values via the view model's <c>From</c> factory. Only contact fields
    /// and notes are editable; the company name and type are immutable after
    /// creation (per the domain) and rendered as read-only in the view.
    /// </summary>
    /// <param name="company">The resolved company from step 1 (non-null).</param>
    /// <returns>The edit form view.</returns>
    private IActionResult RenderEditForm(CompanyDetailsDto company)
        => View(CompanyEditViewModel.From(company));

    /// <summary>
    /// Step 1 of POST Edit — re-renders the form with the current model when MVC's
    /// format validation (DataAnnotations on <see cref="CompanyEditViewModel"/>)
    /// fails. Model-state errors are already populated by the framework, so the
    /// view's validation summary displays them without further plumbing.
    /// </summary>
    /// <param name="model">The bound form model.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> re-rendering the form with validation errors, or
    /// <c>null</c> when the model is valid and the pipeline should continue.
    /// </returns>
    private IActionResult? RejectInvalidModelState(CompanyEditViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Edit — delegates to the Application service to update the
    /// company's contact information. The service enforces <c>EntityActiveGuard</c>
    /// (archived companies cannot be edited — must reactivate first) and contact
    /// field validation via the <c>CompanyContact</c> value object.
    /// </summary>
    /// <param name="model">The validated form model.</param>
    /// <param name="ct">Cancellation token.</param>
    private Task UpdateContactAsync(CompanyEditViewModel model, CancellationToken ct)
    {
        return _write.UpdateContactAsync(
            model.CompanyId,
            model.ContactName,
            model.ContactPhone,
            model.ContactEmail,
            model.Notes,
            ct);
    }

    /// <summary>
    /// Step 3 of POST Edit — sets the success flash message and redirects to the
    /// company's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>CompaniesDetailsController</c>, not this
    /// edit controller. The explicit controller name is required after the workflow
    /// split (Track A fix).
    /// </para>
    /// </summary>
    /// <param name="companyId">The ID of the company that was edited.</param>
    /// <returns>A redirect to <c>CompaniesDetails.Details</c> for the edited company.</returns>
    private IActionResult RedirectToCompanyDetailsWithSuccess(Guid companyId)
    {
        TempData["Success"] = "Contact information updated.";
        return RedirectToAction("Details", "CompaniesDetails", new { id = companyId });
    }
}