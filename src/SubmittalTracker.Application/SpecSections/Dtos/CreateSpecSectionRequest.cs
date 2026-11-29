namespace SubmittalTracker.Application.SpecSections.Dtos;

public sealed record CreateSpecSectionRequest
{
    public string Code { get; init; } = null!;
    public string Title { get; init; } = null!;
}