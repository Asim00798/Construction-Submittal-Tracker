using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Features.SpecSections.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.SpecSections.List.ViewModels;

public sealed class SpecSectionListViewModel
{
    public string? SearchTerm { get; init; }
    public SpecSectionStatus? StatusFilter { get; init; }
    public PagedListViewModel<SpecSectionListItemViewModel> Pager { get; init; } = null!;
}