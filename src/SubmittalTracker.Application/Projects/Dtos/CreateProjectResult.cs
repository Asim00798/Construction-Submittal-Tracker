namespace SubmittalTracker.Application.Projects.Dtos;

public sealed record CreateProjectResult
{
    public Guid ProjectId { get; init; }
}