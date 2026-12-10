using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Submittals.List.ViewModels;

public sealed class SubmittalListViewModel
{
    public string? SearchTerm { get; init; }
    public Guid? ProjectIdFilter { get; init; }
    public Guid? SpecSectionIdFilter { get; init; }
    public Guid? CompanyIdFilter { get; init; }
    public SubmittalStatus? StatusFilter { get; init; }
    public bool? OverdueOnly { get; init; }

    public IReadOnlyList<SubmittalListItemViewModel> Items { get; init; } = Array.Empty<SubmittalListItemViewModel>();
    public PagerInfo Pager { get; init; } = new();

    public IReadOnlyList<FilterOption> Projects { get; init; } = Array.Empty<FilterOption>();
    public IReadOnlyList<FilterOption> Companies { get; init; } = Array.Empty<FilterOption>();
    public IReadOnlyList<FilterOption> SpecSections { get; init; } = Array.Empty<FilterOption>();
}

public sealed record FilterOption(Guid? Value, string Label);