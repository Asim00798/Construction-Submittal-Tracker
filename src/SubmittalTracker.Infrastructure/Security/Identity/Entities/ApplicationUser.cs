using Microsoft.AspNetCore.Identity;

namespace SubmittalTracker.Infrastructure.Security.Identity.Entities;

/// <summary>
/// ASP.NET Core Identity principal. Holds authentication data only (User name, email,
/// password hash, security stamp, lockout state). All business data — Role, Status,
/// DisplayName, DeactivatedAt — lives on the domain
/// <see cref="Domain.Users.Entities.User"/> entity, joined by shared Id.
/// <para>
/// This type is intentionally empty. Adding business properties here would create a
/// second source of truth for those properties. See Security Design §4.1 (IU-01..IU-04)
/// and §4.6 (RT-01..RT-05).
/// </para>
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{}