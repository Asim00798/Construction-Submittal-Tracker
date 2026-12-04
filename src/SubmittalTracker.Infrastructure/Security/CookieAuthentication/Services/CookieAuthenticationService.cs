using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Infrastructure.Security.Identity.Services;
using System.Security.Claims;

namespace SubmittalTracker.Infrastructure.Security.CookieAuthentication.Services;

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

    // ── Sign-in ─────────────────────────────────────────────────────

    public async Task<SignInResult> SignInAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct = default)
    {
        // 1. Find the Identity user.
        var appUser = await _userManager.FindByEmailAsync(email);
        if (appUser is null)
            return SignInResult.Failed;

        // 2. Validate credentials (call + lockout decision + failure log).
        var credentialResult = await ValidateCredentialsAsync(appUser, email, password);
        if (!credentialResult.Succeeded)
            return credentialResult;

        // 3. Load and authorize the business user. Missing row or inactive status
        //    both resolve to NotAllowed — a deactivated user cannot obtain a new
        //    session. Existing sessions are invalidated separately via InvalidateAllAsync.
        var businessUser = await GetActiveBusinessUserAsync(appUser.Id, ct);
        if (businessUser is null)
            return SignInResult.NotAllowed;

        // 4. Issue the authentication cookie with business claims.
        await _signInManager.SignInWithClaimsAsync(
            appUser,
            rememberMe,
            BuildBusinessClaims(businessUser));

        // 5. Log successful authentication.
        _logger.LogInformation(
            "User {UserId} ({Email}, Role={Role}) signed in.",
            businessUser.Id, businessUser.Email.Value, businessUser.Role);

        return SignInResult.Success;
    }

    // ── Sign-out ────────────────────────────────────────────────────

    public async Task SignOutAsync()
    {
        await _signInManager.SignOutAsync();
    }

    // ── Session invalidation ────────────────────────────────────────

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

        await RotateSecurityStampAsync(appUser, userId);

        _logger.LogInformation(
            "Security stamp rotated for user {UserId} — active sessions will fail " +
            "validation on next request.",
            userId);
    }

    // ── Extracted helpers ───────────────────────────────────────────

    /// <summary>
    /// Checks credentials with lockout-on-failure and logs a warning on failure,
    /// distinguishing lockout from invalid credentials for operational diagnosis.
    /// The returned <see cref="SignInResult"/> is passed through unchanged so the
    /// caller renders the same generic error for every failure (no user enumeration
    /// — Security Design §3.6).
    /// </summary>
    private async Task<SignInResult> ValidateCredentialsAsync(
        ApplicationUser appUser,
        string email,
        string password)
    {
        var result = await _signInManager.CheckPasswordSignInAsync(
            appUser,
            password,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            _logger.LogWarning(
                "Sign-in failed for {Email}: {Reason}",
                email,
                result.IsLockedOut ? "lockout" : "invalid credentials");
        }

        return result;
    }

    /// <summary>
    /// Loads the business user for the given Identity user and verifies it is Active.
    /// Returns <c>null</c> when the caller should reject the sign-in (missing row
    /// or inactive status). The distinguishing reason is logged here for operational
    /// diagnosis, but both cases resolve to the same external result (no user
    /// enumeration).
    /// </summary>
    private async Task<User?> GetActiveBusinessUserAsync(Guid userId, CancellationToken ct)
    {
        var businessUser = await _context.BusinessUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (businessUser is null)
        {
            _logger.LogError(
                "Business user row missing for authenticated Identity user {UserId}. " +
                "Sign-in refused.",
                userId);
            return null;
        }

        if (businessUser.Status != UserStatus.Active)
        {
            _logger.LogWarning(
                "Sign-in refused for deactivated user {UserId}.",
                userId);
            return null;
        }

        return businessUser;
    }

    /// <summary>
    /// Builds the claim set written into the authentication cookie:
    /// <see cref="ClaimTypes.NameIdentifier"/>, <see cref="ClaimTypes.Email"/>, and
    /// <see cref="CurrentUserService.BusinessRoleClaimType"/>. The role claim type
    /// is read by <see cref="CurrentUserService"/> on every request — the shared
    /// constant prevents a rename in one place from silently breaking authorization
    /// in the other.
    /// </summary>
    private static IEnumerable<Claim> BuildBusinessClaims(User businessUser)
    {
        return new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, businessUser.Id.ToString()),
            new(ClaimTypes.Email, businessUser.Email.Value),
            new(CurrentUserService.BusinessRoleClaimType, businessUser.Role.ToString())
        };
    }

    /// <summary>
    /// Rotates the user's Identity security stamp. Rotation is the mechanism that
    /// causes active cookies to fail validation at the next
    /// <see cref="SecurityStampValidator"/> tick (5-min interval, configured in
    /// <c>CookieAuthenticationExtension</c>).
    /// </summary>
    private async Task RotateSecurityStampAsync(
        ApplicationUser appUser,
        Guid userId)
    {
        var result = await _userManager.UpdateSecurityStampAsync(appUser);

        if (!result.Succeeded)
        {
            var reasons = string.Join(
                "; ",
                result.Errors.Select(e => $"{e.Code}: {e.Description}"));

            throw new InvalidOperationException(
                $"Security stamp rotation failed for user {userId}: {reasons}");
        }
    }
}