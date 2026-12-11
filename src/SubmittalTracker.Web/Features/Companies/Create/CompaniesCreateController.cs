using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Web.Features.Companies.Create.ViewModels;

namespace SubmittalTracker.Web.Features.Companies.Create;

[Authorize(Policy = "Admin")]
public sealed class CompaniesCreateController : Controller
{
    private readonly ICompaniesService _write;

    public CompaniesCreateController(ICompaniesService write)
    {
        _write = write;
    }

    // ── GET: render empty create form ───────────────────────────────

    [HttpGet]
    public IActionResult Create()
        => RenderCreateForm(new CompanyCreateViewModel());

    // ── POST: create a new company ──────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyCreateViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Create the company via the Application service.
        var result = await CreateCompanyAsync(model, ct);

        // Step 3 — Confirm and redirect to the new company's detail page.
        return RedirectToCompanyDetailsWithSuccess(result, model.Name);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null on success (pipeline continues)
    // or a non-null IActionResult on failure (pipeline short-circuits). Decision
    // logic for *why* a step failed lives inside the helper that owns the check.

    /// <summary>
    /// Renders the empty create form. Used by the initial GET and (potentially)
    /// by future flows that need to show the form fresh — e.g., after a "Start over"
    /// action — without duplicating the view invocation.
    /// </summary>
    /// <param name="model">The view model to render with (typically empty).</param>
    /// <returns>The create form view.</returns>
    private IActionResult RenderCreateForm(CompanyCreateViewModel model)
        => View(model);

    /// <summary>
    /// Step 1 of POST Create — re-renders the form with the current model when
    /// MVC's format validation (DataAnnotations on <see cref="CompanyCreateViewModel"/>)
    /// fails. Model-state errors are already populated by the framework, so the
    /// view's validation summary displays them without further plumbing.
    /// </summary>
    /// <param name="model">The bound form model.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> re-rendering the form with validation errors, or
    /// <c>null</c> when the model is valid and the pipeline should continue.
    /// </returns>
    private IActionResult? RejectInvalidModelState(CompanyCreateViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Create — delegates to the Application service to create the
    /// company. The service enforces business rules (unique name per tenant, valid
    /// type, contact field validation) and returns the new company's identifier.
    /// </summary>
    /// <param name="model">The validated form model.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The creation result carrying the new company's ID.</returns>
    private Task<CreateCompanyResult> CreateCompanyAsync(
    CompanyCreateViewModel model,
    CancellationToken ct)
    {
        return _write.CreateCompanyAsync(new CreateCompanyRequest
        {
            Name = model.Name,
            Type = model.Type!.Value,   // ← safe: [Required] + [ModelState.IsValid] guarantees non-null
            ContactName = model.ContactName,
            ContactPhone = model.ContactPhone,
            ContactEmail = model.ContactEmail,
            Notes = model.Notes
        }, ct);
    }

    /// <summary>
    /// Step 3 of POST Create — sets the success flash message and redirects to the
    /// new company's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>CompaniesDetailsController</c>, not this
    /// create controller. The explicit controller name is required after the
    /// workflow split (Track A fix).
    /// </para>
    /// </summary>
    /// <param name="result">The creation result carrying the new company ID.</param>
    /// <param name="companyName">The company name, for the success flash message.</param>
    /// <returns>A redirect to <c>CompaniesDetails.Details</c> for the new company.</returns>
    private IActionResult RedirectToCompanyDetailsWithSuccess(
        CreateCompanyResult result,
        string companyName)
    {
        TempData["Success"] = $"Company '{companyName}' created.";
        return RedirectToAction("Details", "CompaniesDetails", new { id = result.CompanyId });
    }
}