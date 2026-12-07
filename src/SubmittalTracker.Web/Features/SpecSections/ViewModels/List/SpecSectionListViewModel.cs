using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.ViewModels.List;

public sealed class SpecSectionListViewModel
{
    public string? SearchTerm { get; init; }
    public SpecSectionStatus? StatusFilter { get; init; }
    public PagedListViewModel<SpecSectionListItemViewModel> Pager { get; init; } = null!;
}