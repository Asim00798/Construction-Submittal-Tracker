using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Features.SpecSections.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.SpecSections.List;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsListController : Controller
{
    private const int PageSize = 20;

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
        // Step 1 — Build the filter from query-string parameters.
        var filter = BuildFilter(searchTerm, statusFilter);

        // Step 2 — Query the paginated list from the Application service.
        var result = await QueryPagedAsync(filter, page, ct);

        // Step 3 — Render the list view with the echoed filters and mapped pager.
        return RenderListView(searchTerm, statusFilter, result);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Index — assembles the filter from query-string parameters.
    /// </summary>
    private static SpecSectionListFilter BuildFilter(
        string? searchTerm, SpecSectionStatus? statusFilter)
        => new()
        {
            SearchTerm = searchTerm,
            Status = statusFilter
        };

    /// <summary>
    /// Step 2 of GET Index — queries the paginated spec-section list.
    /// </summary>
    private Task<PagedResult<SpecSectionListItemDto>> QueryPagedAsync(
        SpecSectionListFilter filter, int page, CancellationToken ct)
        => _read.ListAsync(filter, page, PageSize, ct);

    /// <summary>
    /// Step 3 of GET Index — renders the list view, echoing the filter values back
    /// so the form stays populated across GET submissions.
    /// </summary>
    private IActionResult RenderListView(
        string? searchTerm,
        SpecSectionStatus? statusFilter,
        PagedResult<SpecSectionListItemDto> result)
    {
        return View(new SpecSectionListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter,
            Pager = BuildPagedViewModel(result)
        });
    }

    /// <summary>
    /// Maps the Application-layer paged result into the Web-layer paged view model.
    /// Same shape as the equivalent helpers in Companies and Projects list
    /// controllers — extraction candidate for the cleanup pass.
    /// </summary>
    private static PagedListViewModel<SpecSectionListItemViewModel> BuildPagedViewModel(
        PagedResult<SpecSectionListItemDto> result)
    {
        return new PagedListViewModel<SpecSectionListItemViewModel>
        {
            Items = result.Items.Select(SpecSectionListItemViewModel.From).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount
        };
    }
}