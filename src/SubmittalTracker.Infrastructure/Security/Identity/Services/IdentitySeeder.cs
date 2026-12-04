using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Security.Identity.Services;

/// <summary>
/// Seeds the initial System Administrator account on first startup.
/// Idempotent: no-ops if any user already exists. The seed password is read from
/// configuration (<c>Identity:Seed:AdminPassword</c>) — never hardcoded.
/// <para>
/// Called from <c>Program.cs</c> in a startup scope:
/// <code>
/// using var scope = app.Services.CreateScope();
/// await scope.ServiceProvider.GetRequiredService&lt;IdentitySeeder&gt;().SeedAsync();
/// </code>
/// </para>
/// </summary>
public sealed class IdentitySeeder
{
    private readonly SubmittalTrackerDbContext _context;
    private readonly IUserProvisioningService _provisioning;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IdentitySeeder> _logger;

    public IdentitySeeder(
        SubmittalTrackerDbContext context,
        IUserProvisioningService provisioning,
        IConfiguration configuration,
        ILogger<IdentitySeeder> logger)
    {
        _context = context;
        _provisioning = provisioning;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        // 1. Idempotent — nothing to do if any user already exists.
        if (await HasAnyUsersAsync(ct))
        {
            _logger.LogDebug("IdentitySeeder: users already exist, skipping seed.");
            return;
        }

        // 2. Read and validate seed configuration. Missing config is a legitimate
        //    operational state (deferred admin provisioning), not an error.
        if (!TryLoadSeedConfiguration(out var email, out var password, out var displayName))
            return;

        // 3. Provision the initial admin. A provisioning failure is logged but not
        //    rethrown — starting without an admin is recoverable by fixing configuration.
        if (!await TryProvisionAdminAsync(email, displayName, password, ct))
            return;

        // 4. Log success.
        _logger.LogWarning(
            "IdentitySeeder: initial System Administrator '{Email}' created. " +
            "Change the seed password immediately after first login.",
            email);
    }

    // ── Extracted helpers ───────────────────────────────────────────

    /// <summary>
    /// True when at least one business user exists. Uses the identity-only index;
    /// the count is irrelevant — only existence matters.
    /// </summary>
    private Task<bool> HasAnyUsersAsync(CancellationToken ct) =>
        _context.BusinessUsers.AnyAsync(ct);

    /// <summary>
    /// Reads the three seed settings and validates that the two required ones are
    /// present. <paramref name="displayName"/> is optional (falls back to a default).
    /// Returns <c>false</c> (after logging) when required settings are missing —
    /// this is a legitimate operational state, not a failure.
    /// </summary>
    private bool TryLoadSeedConfiguration(
        out string email,
        out string password,
        out string displayName)
    {
        email = _configuration["Identity:Seed:AdminEmail"] ?? string.Empty;
        password = _configuration["Identity:Seed:AdminPassword"] ?? string.Empty;
        displayName = _configuration["Identity:Seed:AdminDisplayName"] ?? "System Administrator";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning(
                "IdentitySeeder: no users exist but Identity:Seed:AdminEmail / " +
                "Identity:Seed:AdminPassword are not configured. Skipping initial admin seed. " +
                "Configure these values to enable first login.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Attempts to provision the initial admin. Returns <c>true</c> on success,
    /// <c>false</c> when provisioning fails with a domain exception (invalid email,
    /// display name, or password policy violation). Never rethrows — the app can
    /// start without an admin and the operator can fix the configuration.
    /// </summary>
    private async Task<bool> TryProvisionAdminAsync(
    string email,
    string displayName,
    string password,
    CancellationToken ct)
    {
        try
        {
            await _provisioning.CreateUserAsync(
                email, displayName, UserRole.SystemAdministrator, password, ct);
            return true;
        }
        catch (DomainException ex)
        {
            _logger.LogError(ex,
                "IdentitySeeder: could not create initial admin '{Email}'. " +
                "The app will start without an admin account; fix the seed configuration " +
                "and restart. Reason: {Reason}",
                email, ex.Message);
            return false;
        }
        catch (ConflictException ex)
        {
            _logger.LogError(ex,
                "IdentitySeeder: seed email '{Email}' already exists in AspNetUsers but no " +
                "business user exists — data inconsistency (orphaned Identity row). " +
                "The app will start without an admin. Manually reconcile AspNetUsers and Users.",
                email);
            return false;
        }
    }
}