using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record RevisionSummaryDto
{
    public Guid RevisionId { get; init; }
    public int RevisionNumber { get; init; }
    public DateTimeOffset? SubmittedAt { get; init; }
    public Guid? SubmittedByUserId { get; init; }
    public DateOnly? ReturnByDate { get; init; }
    public DateOnly? PlannedReturnByDate { get; init; }
    public int DocumentCount { get; init; }
    public IReadOnlyList<(Guid DocumentId, Guid FileId, DateTimeOffset UploadedAt)> Documents { get; init; }
        = Array.Empty<(Guid DocumentId, Guid FileId, DateTimeOffset UploadedAt)>();
    public Guid? ReviewerUserId { get; init; }
    public ReviewDecision? Decision { get; init; }
    public string? Comments { get; init; }
    public DateTimeOffset? DecidedAt { get; init; }
    public DateTimeOffset? AcknowledgedAt { get; init; }
}