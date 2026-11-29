using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Dtos;

public sealed record CurrentUserDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = null!;
    public string DisplayName { get; init; } = null!;
    public UserRole Role { get; init; }
    public IReadOnlyList<Guid> ProjectMemberships { get; init; } = Array.Empty<Guid>();
}