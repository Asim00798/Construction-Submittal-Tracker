using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record SubmittalListFilter
{
    public Guid? ProjectId { get; init; }
    public Guid? SpecSectionId { get; init; }
    public SubmittalStatus? Status { get; init; }
    public Guid? ResponsibleCompanyId { get; init; }
    public string? SearchTerm { get; init; }
}