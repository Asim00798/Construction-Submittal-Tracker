using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Contracts;

/// <summary>
/// Resolves the authenticated user's business identity. Read-only; never mutates.
/// Implemented by Infrastructure (reads from HTTP context + business User entity).
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Claim type written by CookieAuthenticationService at sign-in and read by
    /// every layer that needs to know the caller's business role. Single source
    /// of truth for the claim name.
    /// </summary>
    const string BusinessRoleClaimType = "BusinessRole";

    Guid? UserId { get; }
    UserRole? Role { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }

    Task<IReadOnlyList<Guid>> GetProjectMembershipsAsync(CancellationToken ct = default);
}