using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Dtos;

public sealed record UserListItemDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = null!;
    public string DisplayName { get; init; } = null!;
    public UserRole Role { get; init; }
    public UserStatus Status { get; init; }
}