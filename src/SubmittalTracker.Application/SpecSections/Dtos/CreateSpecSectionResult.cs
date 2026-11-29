namespace SubmittalTracker.Application.SpecSections.Dtos;

public sealed record CreateSpecSectionResult
{
    public Guid SpecSectionId { get; init; }
}