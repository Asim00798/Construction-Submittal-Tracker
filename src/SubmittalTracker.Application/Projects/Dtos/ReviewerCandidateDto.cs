namespace SubmittalTracker.Application.Projects.Dtos;

public sealed record ReviewerCandidateDto
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = null!;
    public string Email { get; init; } = null!;
}