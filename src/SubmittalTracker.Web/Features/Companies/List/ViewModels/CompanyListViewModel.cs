using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Companies.List.ViewModels;

public sealed class CompanyListViewModel
{
    public string? SearchTerm { get; init; }
    public CompanyStatus? StatusFilter { get; init; }
    public CompanyType? TypeFilter { get; init; }
    public PagedListViewModel<CompanyListItemViewModel> Pager { get; init; } = null!;
}