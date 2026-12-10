using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Submittals.List.ViewModels
{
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
}
