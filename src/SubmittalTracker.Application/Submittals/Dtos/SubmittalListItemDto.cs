using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record SubmittalListItemDto
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = null!;
    public string Title { get; init; } = null!;
    public SubmittalStatus Status { get; init; }
    public Guid ProjectId { get; init; }
    public Guid SpecSectionId { get; init; }
    public Guid ResponsibleCompanyId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }
}