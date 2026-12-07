using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Companies.ViewModels.List;

public sealed class CompanyListViewModel
{
    public string? SearchTerm { get; init; }
    public CompanyStatus? StatusFilter { get; init; }
    public CompanyType? TypeFilter { get; init; }
    public PagedListViewModel<CompanyListItemViewModel> Pager { get; init; } = null!;
}