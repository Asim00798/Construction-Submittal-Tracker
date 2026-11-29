using SubmittalTracker.Domain.SpecSections.Enums;

namespace SubmittalTracker.Application.SpecSections.Dtos;

public sealed record SpecSectionDetailsDto
{
    public Guid SpecSectionId { get; init; }
    public string Code { get; init; } = null!;
    public string Title { get; init; } = null!;
    public SpecSectionStatus Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}