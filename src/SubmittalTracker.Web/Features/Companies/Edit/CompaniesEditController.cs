using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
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

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(CompanyEditViewModel.From(dto));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CompanyEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        await _write.UpdateContactAsync(
            model.CompanyId,
            model.ContactName,
            model.ContactPhone,
            model.ContactEmail,
            model.Notes,
            ct);

        TempData["Success"] = "Contact information updated.";
        return RedirectToAction(nameof(Details), new { id = model.CompanyId });
    }
}