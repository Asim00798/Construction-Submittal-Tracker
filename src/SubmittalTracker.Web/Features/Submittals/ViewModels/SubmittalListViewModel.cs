using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.ViewModels;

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

public sealed class SubmittalListItemViewModel
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public string ProjectName { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateOnly? CurrentReturnByDate { get; init; }
    public bool IsOverdue { get; init; }

    public static SubmittalListItemViewModel From(
        SubmittalListItemDto dto, string projectName, DateOnly? currentReturnByDate, bool isOverdue) => new()
        {
            SubmittalId = dto.SubmittalId,
            Number = dto.Number,
            Title = dto.Title,
            StatusBadge = StatusBadgeViewModel.From(dto.Status),
            ProjectName = projectName,
            CreatedAt = dto.CreatedAt,
            CurrentReturnByDate = currentReturnByDate,
            IsOverdue = isOverdue
        };
}

public sealed record FilterOption(Guid? Value, string Label);