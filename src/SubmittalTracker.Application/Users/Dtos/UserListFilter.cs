using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Dtos;

public sealed record UserListFilter
{
    public UserRole? Role { get; init; }
    public UserStatus? Status { get; init; }
    public string? SearchTerm { get; init; }
}