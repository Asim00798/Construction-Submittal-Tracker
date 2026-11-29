using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record SubmittalAuditEntryDto
{
    public Guid TransitionId { get; init; }
    public SubmittalStatus FromStatus { get; init; }
    public SubmittalStatus ToStatus { get; init; }
    public Guid ChangedByUserId { get; init; }
    public DateTimeOffset ChangedAt { get; init; }
    public string? Reason { get; init; }
}