using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record SubmittalDetailsDto
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = null!;
    public string Title { get; init; } = null!;
    public SubmittalType Type { get; init; }
    public SubmittalStatus Status { get; init; }
    public Guid ProjectId { get; init; }
    public Guid SpecSectionId { get; init; }
    public Guid ResponsibleCompanyId { get; init; }
    public Guid? CurrentRevisionId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }
    public IReadOnlyList<RevisionSummaryDto> Revisions { get; init; } = Array.Empty<RevisionSummaryDto>();
}