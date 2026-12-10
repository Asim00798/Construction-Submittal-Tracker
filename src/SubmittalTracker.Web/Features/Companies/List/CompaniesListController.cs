using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Features.Companies.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Companies.Index;

[Authorize(Policy = "Admin")]
public sealed class CompaniesListController : Controller
{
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
}