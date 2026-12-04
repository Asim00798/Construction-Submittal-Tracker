using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Security.Identity.Services;

/// <summary>
/// Resolves the current user's identity from the authentication cookie claims.
/// The business role is delivered as a custom <c>BusinessRole</c> claim added during
/// sign-in (see <c>CookieAuthenticationService.SignInAsync</c>), so the sync properties
/// incur no database round-trip.
/// <para>
/// Status changes (deactivation) take effect at next sign-in. Active sessions are
/// invalidated by <see cref="SecurityStampValidator"/> when the security stamp is
/// updated (default interval 30 minutes; see <c>CookieAuthenticationExtension</c>).
/// </para>
/// </summary>
public sealed class CurrentUserService : ICurrentUserService
{
    /// <summary>
    /// Claim type for the business role. Written by <c>CookieAuthenticationService</c>
    /// during sign-in and read here. Both call sites MUST reference this constant.
    /// </summary>
    public const string BusinessRoleClaimType = "BusinessRole";

    private readonly IHttpContextAccessor _http;
    private readonly SubmittalTrackerDbContext _context;

    public CurrentUserService(IHttpContextAccessor http, SubmittalTrackerDbContext context)
    {
        _http = http;
        _context = context;
    }

    public Guid? UserId
    {
        get
        {
            var claim = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public UserRole? Role
    {
        get
        {
            var claim = _http.HttpContext?.User.FindFirstValue(BusinessRoleClaimType);

            // Enum.TryParse accepts numeric strings that don't correspond to defined
            // values (e.g. "999" parses to (UserRole)999 and returns true). Reject
            // undefined values so downstream `role != UserRole.X` checks don't silently
            // misbehave on a tampered or corrupted claim.
            if (!Enum.TryParse<UserRole>(claim, out var role))
                return null;

            return Enum.IsDefined(role) ? role : null;
        }
    }

    public string? Email =>
        _http.HttpContext?.User.FindFirstValue(ClaimTypes.Email);

    public bool IsAuthenticated =>
        _http.HttpContext?.User.Identity?.IsAuthenticated == true
        && UserId.HasValue
        && Role.HasValue;

    public async Task<IReadOnlyList<Guid>> GetProjectMembershipsAsync(CancellationToken ct = default)
    {
        var userId = UserId;
        if (userId is null) return Array.Empty<Guid>();

        return await _context.Set<ProjectMembership>()
            .AsNoTracking()
            .Where(m => m.UserId == userId.Value)
            .Select(m => m.ProjectId)
            .ToListAsync(ct);
    }
}