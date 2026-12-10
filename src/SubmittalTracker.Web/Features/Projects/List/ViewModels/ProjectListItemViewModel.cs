using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Projects.List.ViewModels
{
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
}
