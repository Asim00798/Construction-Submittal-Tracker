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

    [HttpGet]
    public IActionResult Create() => View(new CompanyCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _write.CreateCompanyAsync(new CreateCompanyRequest
        {
            Name = model.Name,
            Type = model.Type,
            ContactName = model.ContactName,
            ContactPhone = model.ContactPhone,
            ContactEmail = model.ContactEmail,
            Notes = model.Notes
        }, ct);

        TempData["Success"] = $"Company '{model.Name}' created.";
        return RedirectToAction(nameof(Details), new { id = result.CompanyId });
    }    
}