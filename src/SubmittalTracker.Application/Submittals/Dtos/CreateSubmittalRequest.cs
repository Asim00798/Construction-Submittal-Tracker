using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record CreateSubmittalRequest
{
    public Guid ProjectId { get; init; }
    public Guid SpecSectionId { get; init; }
    public Guid ResponsibleCompanyId { get; init; }
    public SubmittalType Type { get; init; }
    public string Title { get; init; } = null!;
}