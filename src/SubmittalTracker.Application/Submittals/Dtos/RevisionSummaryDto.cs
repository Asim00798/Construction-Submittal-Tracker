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

    /// <summary>
    /// Per-revision document references. Uses a named record (not a tuple) because
    /// EF Core's expression-tree translator does not support tuple literals in a
    /// projection that runs against the database.
    /// </summary>
    public IReadOnlyList<SubmittalDocumentRefDto> Documents { get; init; }
        = Array.Empty<SubmittalDocumentRefDto>();

    public Guid? ReviewerUserId { get; init; }
    public ReviewDecision? Decision { get; init; }
    public string? Comments { get; init; }
    public DateTimeOffset? DecidedAt { get; init; }
    public DateTimeOffset? AcknowledgedAt { get; init; }
}