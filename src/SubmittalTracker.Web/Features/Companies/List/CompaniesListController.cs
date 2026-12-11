using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Features.Companies.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Companies.List;

[Authorize(Policy = "Admin")]
public sealed class CompaniesListController : Controller
{
    private const int PageSize = 20;

    private readonly ICompanyQueryService _read;

    public CompaniesListController(ICompanyQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, CompanyStatus? statusFilter, CompanyType? typeFilter,
        int page = 1, CancellationToken ct = default)
    {
        // Step 1 — Build the filter from query-string parameters.
        var filter = BuildFilter(searchTerm, statusFilter, typeFilter);

        // Step 2 — Query the paginated list from the Application service.
        var result = await QueryPagedAsync(filter, page, ct);

        // Step 3 — Render the list view with mapped items and pager metadata.
        return RenderListView(searchTerm, statusFilter, typeFilter, result);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Read action: no short-circuit contract — no failure branches. Every step is
    // a pure transformation; exceptions propagate to GlobalExceptionMiddleware.
    // Contrast with mutation actions, where helpers return null on continue or a
    // non-null IActionResult on failure.

    /// <summary>
    /// Step 1 of GET Index — assembles the filter object from query-string parameters.
    /// Missing filter values remain null and are ignored by the query contract
    /// (all properties on <c>CompanyListFilter</c> are optional).
    /// </summary>
    /// <param name="searchTerm">Free-text search across company name.</param>
    /// <param name="statusFilter">Optional status filter (Active, Archived).</param>
    /// <param name="typeFilter">Optional type filter (GeneralContractor, etc.).</param>
    /// <returns>The filter to pass to the Application query service.</returns>
    private static CompanyListFilter BuildFilter(
        string? searchTerm,
        CompanyStatus? statusFilter,
        CompanyType? typeFilter)
        => new()
        {
            SearchTerm = searchTerm,
            Status = statusFilter,
            Type = typeFilter
        };

    /// <summary>
    /// Step 2 of GET Index — queries the paginated company list from the Application
    /// service. Page size is fixed at <see cref="PageSize"/> so the UI stays
    /// predictable; callers control only the page number via query string. The
    /// query service independently caps page size at a maximum for defense-in-depth.
    /// </summary>
    /// <param name="filter">The filter built in step 1.</param>
    /// <param name="page">The 1-based page number from the query string.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The paged result from the query service.</returns>
    private Task<PagedResult<CompanyListItemDto>> QueryPagedAsync(
        CompanyListFilter filter,
        int page,
        CancellationToken ct)
        => _read.ListAsync(filter, page, PageSize, ct);

    /// <summary>
    /// Step 3 of GET Index — renders the list view. Echoes the current filter values
    /// back to the view so the filter form stays populated across submissions (the
    /// form performs GET requests, so without this echo, inputs would reset on
    /// every filter change).
    /// </summary>
    /// <param name="searchTerm">The original search term, echoed back to the view.</param>
    /// <param name="statusFilter">The original status filter, echoed back to the view.</param>
    /// <param name="typeFilter">The original type filter, echoed back to the view.</param>
    /// <param name="result">The paged result from step 2.</param>
    /// <returns>The rendered list view.</returns>
    private IActionResult RenderListView(
        string? searchTerm,
        CompanyStatus? statusFilter,
        CompanyType? typeFilter,
        PagedResult<CompanyListItemDto> result)
    {
        return View(new CompanyListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter,
            TypeFilter = typeFilter,
            Pager = BuildPagedViewModel(result)
        });
    }

    /// <summary>
    /// Maps the Application-layer paged result into the Web-layer paged view model:
    /// projects each DTO to its corresponding list-item view model, and carries
    /// the paging metadata (page, page size, total count) forward unchanged.
    /// </summary>
    /// <param name="result">The paged result from the query service.</param>
    /// <returns>A paged view model ready for the pager partial.</returns>
    private static PagedListViewModel<CompanyListItemViewModel> BuildPagedViewModel(
        PagedResult<CompanyListItemDto> result)
    {
        return new PagedListViewModel<CompanyListItemViewModel>
        {
            Items = result.Items.Select(CompanyListItemViewModel.From).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount
        };
    }
}