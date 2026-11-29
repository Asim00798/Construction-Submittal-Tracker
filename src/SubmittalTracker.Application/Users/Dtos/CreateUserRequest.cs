using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Dtos;

public sealed record CreateUserRequest
{
    public string Email { get; init; } = null!;
    public string DisplayName { get; init; } = null!;
    public UserRole Role { get; init; }
    public string InitialPassword { get; init; } = null!;
}