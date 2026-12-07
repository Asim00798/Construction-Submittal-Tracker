using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Features.Companies.ViewModels.Archive;
using SubmittalTracker.Web.Features.Companies.ViewModels.Create;
using SubmittalTracker.Web.Features.Companies.ViewModels.Details;
using SubmittalTracker.Web.Features.Companies.ViewModels.Edit;
using SubmittalTracker.Web.Features.Companies.ViewModels.List;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Companies.Controllers;

[Authorize(Policy = "Admin")]
public sealed class CompaniesController : Controller
{
    private readonly ICompaniesService _write;
    private readonly ICompanyQueryService _read;

    public CompaniesController(ICompaniesService write, ICompanyQueryService read)
    {
        _write = write;
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, CompanyStatus? statusFilter, CompanyType? typeFilter,
        int page = 1, CancellationToken ct = default)
    {
        var filter = new CompanyListFilter
        {
            SearchTerm = searchTerm,
            Status = statusFilter,
            Type = typeFilter
        };

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        return View(new CompanyListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter,
            TypeFilter = typeFilter,
            Pager = new PagedListViewModel<CompanyListItemViewModel>
            {
                Items = result.Items.Select(CompanyListItemViewModel.From).ToList(),
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            }
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(CompanyDetailsViewModel.From(dto));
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

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View(new CompanyArchiveViewModel
        {
            CompanyId = id,
            Name = dto.Name,
            IsArchive = dto.Status == CompanyStatus.Active,
            Breadcrumbs = new[]
            {
            BreadcrumbItem.Link("Companies", "/Companies"),
            BreadcrumbItem.Link(dto.Name, $"/Companies/Details/{id}"),
            BreadcrumbItem.Current(dto.Status == CompanyStatus.Active ? "Archive" : "Reactivate")
        }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await _write.ArchiveAsync(id, ct);
        TempData["Success"] = "Company archived.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _write.ReactivateAsync(id, ct);
        TempData["Success"] = "Company reactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}