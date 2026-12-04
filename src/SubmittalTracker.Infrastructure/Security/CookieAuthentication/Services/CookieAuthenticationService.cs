using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Infrastructure.Security.Identity.Services;
using System.Security.Claims;

namespace SubmittalTracker.Infrastructure.Security.CookieAuthentication.Services;

/// <summary>
/// Owns the sign-in / sign-out flow, including injection of the business role claim
/// that <see cref="CurrentUserService"/> reads synchronously.
/// <para>
/// Status is validated at sign-in time: a deactivated user is refused a new session.
/// Active sessions are invalidated by <see cref="SecurityStampValidator"/> when the
/// security stamp is rotated — see <c>CookieAuthenticationExtension</c> for the
/// validation interval.
/// </para>
/// </summary>
public sealed class CookieAuthenticationService : IUserSessionManager
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SubmittalTrackerDbContext _context;
    private readonly ILogger<CookieAuthenticationService> _logger;

    public CookieAuthenticationService(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        SubmittalTrackerDbContext context,
        ILogger<CookieAuthenticationService> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Verifies credentials, checks business user status, and issues a cookie with
    /// the business claims (<c>NameIdentifier</c>, <c>Email</c>, <c>BusinessRole</c>).
    /// Returns the standard <see cref="SignInResult"/> so callers render the same
    /// generic error for every failure (no user enumeration — Security Design §3.6).
    /// </summary>
    public async Task<SignInResult> SignInAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByEmailAsync(email);
        if (appUser is null)
        {
            // Generic failure: caller shows the same message as a wrong password.
            return SignInResult.Failed;
        }

        var check = await _signInManager.CheckPasswordSignInAsync(
            appUser, password, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            _logger.LogWarning(
                "Sign-in failed for {Email}: {Reason}",
                email, check.IsLockedOut ? "lockout" : "invalid credentials");
            return check;
        }

        var businessUser = await _context.BusinessUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == appUser.Id, ct);

        if (businessUser is null)
        {
            _logger.LogError(
                "Business user row missing for authenticated Identity user {UserId}. " +
                "Sign-in refused.", appUser.Id);
            return SignInResult.NotAllowed;
        }

        if (businessUser.Status != UserStatus.Active)
        {
            _logger.LogWarning(
                "Sign-in refused for deactivated user {UserId}.", businessUser.Id);
            return SignInResult.NotAllowed;
        }

        // The BusinessRole claim type is defined once on CurrentUserService. Sign-in
        // writes the claim; CurrentUserService reads it. Sharing the constant prevents
        // a rename in one place from silently breaking authorization in the other.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, businessUser.Id.ToString()),
            new(ClaimTypes.Email, businessUser.Email.Value),
            new(CurrentUserService.BusinessRoleClaimType, businessUser.Role.ToString())
        };

        await _signInManager.SignInWithClaimsAsync(appUser, rememberMe, claims);

        _logger.LogInformation(
            "User {UserId} ({Email}, Role={Role}) signed in.",
            businessUser.Id, businessUser.Email.Value, businessUser.Role);

        return SignInResult.Success;
    }

    public async Task SignOutAsync()
    {
        await _signInManager.SignOutAsync();
    }

    public async Task InvalidateAllAsync(Guid userId, CancellationToken ct = default)
    {
        var appUser = await _userManager.FindByIdAsync(userId.ToString());

        if (appUser is null)
        {
            _logger.LogWarning(
                "Session invalidation skipped: ApplicationUser {UserId} not found. " +
                "Data inconsistency between Users and AspNetUsers.",
                userId);
            return;
        }

        var result = await _userManager.UpdateSecurityStampAsync(appUser);

        if (!result.Succeeded)
        {
            var reasons = string.Join("; ",
                result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            throw new InvalidOperationException(
                $"Security stamp rotation failed for user {userId}: {reasons}");
        }

        _logger.LogInformation(
            "Security stamp rotated for user {UserId} — active sessions will fail " +
            "validation on next request.",
            userId);
    }
}