namespace SubmittalTracker.Application.Users.Dtos;

public sealed record CreateUserResult
{
    public Guid UserId { get; init; }
}