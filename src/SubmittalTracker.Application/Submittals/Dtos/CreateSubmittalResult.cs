namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record CreateSubmittalResult
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = null!;
}