using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Features.SpecSections.ViewModels.Archive;
using SubmittalTracker.Web.Features.SpecSections.ViewModels.Create;
using SubmittalTracker.Web.Features.SpecSections.ViewModels.Details;
using SubmittalTracker.Web.Features.SpecSections.ViewModels.List;
using SubmittalTracker.Web.Features.SpecSections.ViewModels.Rename;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Controllers;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsController : Controller
{
    private readonly ISpecSectionsService _write;
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsController(ISpecSectionsService write, ISpecSectionQueryService read)
    {
        _write = write;
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, SpecSectionStatus? statusFilter,
        int page = 1, CancellationToken ct = default)
    {
        var filter = new SpecSectionListFilter
        {
            SearchTerm = searchTerm,
            Status = statusFilter
        };

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        return View(new SpecSectionListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter,
            Pager = new PagedListViewModel<SpecSectionListItemViewModel>
            {
                Items = result.Items.Select(SpecSectionListItemViewModel.From).ToList(),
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
        return View(SpecSectionDetailsViewModel.From(dto));
    }

    [HttpGet]
    public IActionResult Create() => View(new SpecSectionCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecSectionCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _write.CreateAsync(new CreateSpecSectionRequest
        {
            Code = model.Code,
            Title = model.Title
        }, ct);

        TempData["Success"] = $"Spec section '{model.Code}' created.";
        return RedirectToAction(nameof(Details), new { id = result.SpecSectionId });
    }

    [HttpGet]
    public async Task<IActionResult> Rename(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(SpecSectionRenameViewModel.From(dto));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(SpecSectionRenameViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        await _write.RenameAsync(model.SpecSectionId, model.Title, ct);

        TempData["Success"] = "Spec section renamed.";
        return RedirectToAction(nameof(Details), new { id = model.SpecSectionId });
    }

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View(new SpecSectionArchiveViewModel
        {
            SpecSectionId = id,
            Code = dto.Code,
            Title = dto.Title,
            IsArchive = dto.Status == SpecSectionStatus.Active,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Spec sections", "/SpecSections"),
                BreadcrumbItem.Link($"{dto.Code} - {dto.Title}", $"/SpecSections/Details/{id}"),
                BreadcrumbItem.Current(dto.Status == SpecSectionStatus.Active ? "Archive" : "Reactivate")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await _write.ArchiveAsync(id, ct);
        TempData["Success"] = "Spec section archived.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _write.ReactivateAsync(id, ct);
        TempData["Success"] = "Spec section reactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}