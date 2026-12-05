using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.ViewModels;

public sealed class ProjectListViewModel
{
    public string? SearchTerm { get; init; }
    public ProjectStatus? StatusFilter { get; init; }
    public PagedListViewModel<ProjectListItemViewModel> Pager { get; init; } = null!;
}

public sealed class ProjectListItemViewModel
{
    public Guid ProjectId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int DefaultReviewPeriodDays { get; init; }
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;

    public static ProjectListItemViewModel From(ProjectListItemDto dto) => new()
    {
        ProjectId = dto.ProjectId,
        Number = dto.Number,
        Name = dto.Name,
        DefaultReviewPeriodDays = dto.DefaultReviewPeriodDays,
        StatusBadge = StatusBadgeViewModel.From(dto.Status)
    };
}