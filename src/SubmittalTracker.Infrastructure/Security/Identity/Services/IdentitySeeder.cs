using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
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
        // Idempotent: nothing to do if any user already exists.
        if (await _context.BusinessUsers.AnyAsync(ct))
        {
            _logger.LogDebug("IdentitySeeder: users already exist, skipping seed.");
            return;
        }

        var email = _configuration["Identity:Seed:AdminEmail"];
        var password = _configuration["Identity:Seed:AdminPassword"];
        var displayName = _configuration["Identity:Seed:AdminDisplayName"] ?? "System Administrator";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning(
                "IdentitySeeder: no users exist but Identity:Seed:AdminEmail / " +
                "Identity:Seed:AdminPassword are not configured. Skipping initial admin seed. " +
                "Configure these values to enable first login.");
            return;
        }

        try
        {
            await _provisioning.CreateUserAsync(
                email, displayName, UserRole.SystemAdministrator, password, ct);

            _logger.LogWarning(
                "IdentitySeeder: initial System Administrator '{Email}' created. " +
                "Change the seed password immediately after first login.",
                email);
        }
        catch (DomainException ex)
        {
            _logger.LogError(
                ex,
                "IdentitySeeder: could not create initial admin '{Email}' with the configured " +
                "password. Check Identity:Seed:AdminPassword meets the password policy " +
                "(12+ chars, uppercase, lowercase, digit, symbol). The app will start without " +
                "an admin account; configure a valid seed password and restart.",
                email);

            // Do NOT rethrow — starting without admin is recoverable by fixing config + restart.
        }

        _logger.LogWarning(
            "IdentitySeeder: initial System Administrator '{Email}' created. " +
            "Change the seed password immediately after first login.",
            email);
    }
}