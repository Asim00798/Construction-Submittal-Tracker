namespace SubmittalTracker.Application.Projects.Dtos;

public sealed record CreateProjectRequest
{
    public string Number { get; init; } = null!;
    public string Name { get; init; } = null!;
    public int DefaultReviewPeriodDays { get; init; }
}