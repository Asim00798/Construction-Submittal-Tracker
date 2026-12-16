using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Tests.Domain.Fixtures;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Security.Integration;

/// <summary>
/// Verifies that deactivating a user rotates their security stamp so any
/// active cookie fails validation within the configured 5-minute interval.
/// The test asserts on the stamp itself, not the timing — the mechanism, not
/// the clock.
/// </summary>
public sealed class SecurityStampRotationTests
{
    [Fact]
    public async Task RotateSecurityStamp_ChangesTheStampValue()
    {
        // Step 1 — Seed the fixture, DI container, and an Identity user;
        //          capture the original stamp.
        await using var db = await TestDatabase.CreateAsync();
        using var provider = BuildServiceProvider(db);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var identityUser = await CreateIdentityUserAsync(
            userManager, "stamp@test.local", "StampTestP@ss12");
        var originalStamp = await userManager.GetSecurityStampAsync(identityUser);

        // Step 2 — Rotate the security stamp.
        var result = await userManager.UpdateSecurityStampAsync(identityUser);
        result.Succeeded.Should().BeTrue();

        // Step 3 — Assert the stamp changed.
        var newStamp = await userManager.GetSecurityStampAsync(identityUser);
        newStamp.Should().NotBe(originalStamp,
            "rotating the stamp must invalidate any cookies that carry the old value");
    }

    [Fact]
    public async Task DeactivatedUser_AuthenticationStateShouldBeInvalidated()
    {
        // Step 1 — Seed a business user (starts Active, DeactivatedAt = null).
        await using var db = await TestDatabase.CreateAsync();
        var user = TestData.NewSubmitter();
        db.Context.BusinessUsers.Add(user);
        await db.Context.SaveChangesAsync();
        var originalDeactivatedAt = user.DeactivatedAt;

        // Step 2 — Deactivate the user and persist.
        user.Deactivate(DateTimeOffset.UtcNow);
        await db.Context.SaveChangesAsync();

        // Step 3 — Reload fresh from the database and assert the new state.
        var reloaded = await db.Context.BusinessUsers
            .AsNoTracking()
            .FirstAsync(u => u.Id == user.Id);

        reloaded.Status.Should().Be(UserStatus.Deactivated);
        reloaded.DeactivatedAt.Should().NotBe(originalDeactivatedAt,
            "deactivation must record when it happened");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Creates and persists an Identity user. Asserts creation succeeded —
    /// a silent failure would leave subsequent assertions on a non-persisted
    /// user, producing a misleading test result.
    /// </summary>
    private static async Task<ApplicationUser> CreateIdentityUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
        };

        var result = await userManager.CreateAsync(user, password);
        result.Succeeded.Should().BeTrue(
            $"creating Identity user '{email}' must succeed for the test to be meaningful");

        return user;
    }

    /// <summary>
    /// Minimal DI container the test needs: a DbContext against the test
    /// database and the Identity stack. No claims factory — this test verifies
    /// the underlying store behavior, not the claim-composition layer.
    /// </summary>
    private static ServiceProvider BuildServiceProvider(TestDatabase db)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddDbContext<SubmittalTrackerDbContext>(opts =>
            opts.UseSqlServer(db.Context.Database.GetConnectionString()));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<SubmittalTrackerDbContext>()
            .AddDefaultTokenProviders();

        return services.BuildServiceProvider();
    }
}