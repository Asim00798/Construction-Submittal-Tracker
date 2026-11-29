using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Contracts;

/// <summary>
/// Resolves the authenticated user's business identity. Read-only; never mutates.
/// Implemented by Infrastructure (reads from HTTP context + business User entity).
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    UserRole? Role { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }

    Task<IReadOnlyList<Guid>> GetProjectMembershipsAsync(CancellationToken ct = default);
}