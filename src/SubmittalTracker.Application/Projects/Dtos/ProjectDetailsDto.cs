using SubmittalTracker.Domain.Projects.Enums;

namespace SubmittalTracker.Application.Projects.Dtos;

public sealed record ProjectDetailsDto
{
    public Guid ProjectId { get; init; }
    public string Number { get; init; } = null!;
    public string Name { get; init; } = null!;
    public ProjectStatus Status { get; init; }
    public int DefaultReviewPeriodDays { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public IReadOnlyList<Guid> SpecSectionIds { get; init; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> MemberIds { get; init; } = Array.Empty<Guid>();
}