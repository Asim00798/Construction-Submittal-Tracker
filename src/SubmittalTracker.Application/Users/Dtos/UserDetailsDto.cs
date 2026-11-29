using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Dtos;

public sealed record UserDetailsDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = null!;
    public string DisplayName { get; init; } = null!;
    public UserRole Role { get; init; }
    public UserStatus Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? DeactivatedAt { get; init; }
}