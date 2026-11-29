using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Projects.Dtos;

public sealed record ProjectMemberDto
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = null!;
    public string Email { get; init; } = null!;
    public UserRole Role { get; init; }
    public DateTimeOffset AddedAt { get; init; }
}