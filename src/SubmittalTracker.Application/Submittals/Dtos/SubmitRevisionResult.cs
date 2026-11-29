namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record SubmitRevisionResult
{
    public Guid SubmittalId { get; init; }
    public Guid RevisionId { get; init; }
    public int RevisionNumber { get; init; }
    public DateOnly ReturnByDate { get; init; }
}