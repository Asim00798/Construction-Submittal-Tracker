using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Features.SpecSections.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.SpecSections.Archive;

[Authorize(Policy = "PM")]
public sealed class SpecSectionsListController : Controller
{
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsListController(ISpecSectionQueryService read)
    {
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
}