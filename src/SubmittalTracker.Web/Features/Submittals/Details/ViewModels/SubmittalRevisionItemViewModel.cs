using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Submittals.Details.ViewModels
{
    public sealed class SubmittalRevisionItemViewModel
    {
        public Guid RevisionId { get; init; }
        public int RevisionNumber { get; init; }
        public bool IsCurrent { get; init; }

        public DateTimeOffset? SubmittedAt { get; init; }
        public string? SubmittedByName { get; init; }
        public DateOnly? ReturnByDate { get; init; }
        public DateOnly? PlannedReturnByDate { get; init; }
        public bool IsOverdue { get; init; }

        public string? ReviewerName { get; init; }
        public ReviewDecision? Decision { get; init; }
        public StatusBadgeViewModel DecisionBadge { get; init; } = null!;
        public string? Comments { get; init; }
        public DateTimeOffset? DecidedAt { get; init; }
        public DateTimeOffset? AcknowledgedAt { get; init; }

        public IReadOnlyList<(Guid DocumentId, Guid FileId, DateTimeOffset UploadedAt)> Documents { get; init; }
            = Array.Empty<(Guid, Guid, DateTimeOffset)>();
    }

}
