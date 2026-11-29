using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Contracts;

/// <summary>
/// The only path for creating a user. Coordinates atomic creation across Identity
/// (authentication) and the business User entity.
/// Implementation in Infrastructure per Security Design §4.4.
/// </summary>
public interface IUserProvisioningService
{
    Task<User> CreateUserAsync(
        string email,
        string displayName,
        UserRole role,
        string initialPassword,
        CancellationToken ct = default);
}