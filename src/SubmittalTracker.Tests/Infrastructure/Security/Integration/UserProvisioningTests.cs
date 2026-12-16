using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Infrastructure.Security.Identity.Services;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Security.Integration;

/// <summary>
/// Verifies the atomic creation of an Identity user and a business User row —
/// the two must share the same Id and commit together or not at all. A failure
/// on either side must leave no partial state.
/// </summary>
public sealed class UserProvisioningTests
{
    [Fact]
    public async Task CreateUser_CreatesBothIdentityAndBusinessRowsWithSameId()
    {
        // Step 1 — Provision the user via the production flow.
        await using var db = await TestDatabase.CreateAsync();
        using var serviceProvider = BuildServiceProvider(db);
        var provisioning = serviceProvider.GetRequiredService<IUserProvisioningService>();
        var user = await provisioning.CreateUserAsync(
            "new@test.local", "New User", UserRole.Submitter, "InitialP@ss1234");

        // Step 2 — Reload both persisted rows (fails fast if either is missing).
        var (business, identity) = await LoadAndAssertBothRowsAsync(db.Context, user.Id);

        // Step 3 — Assert the rows share the same Id and carry the expected data.
        business.Id.Should().Be(identity.Id,
            "both rows must share the same Id — the claims factory relies on it");
        business.Email.Value.Should().Be("new@test.local");
        business.Role.Should().Be(UserRole.Submitter);
    }

    [Fact]
    public async Task CreateUser_WithDuplicateEmail_Throws()
    {
        // Step 1 — Seed a first user with the target email.
        await using var db = await TestDatabase.CreateAsync();
        using var serviceProvider = BuildServiceProvider(db);
        var provisioning = serviceProvider.GetRequiredService<IUserProvisioningService>();
        await provisioning.CreateUserAsync(
            "dup@test.local", "First", UserRole.Submitter, "InitialP@ss1234");

        // Step 2 — Attempt to create a second user with the same email.
        var act = () => provisioning.CreateUserAsync(
            "dup@test.local", "Second", UserRole.Submitter, "InitialP@ss1234");

        // Step 3 — Assert the conflict surfaces as ConflictException.
        await act.Should().ThrowAsync<ConflictException>(
            "duplicate email must throw ConflictException (UC-03 unique constraint)");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Reloads both persisted rows for the given user id and asserts they
    /// exist. The business User row lives on
    /// <see cref="SubmittalTrackerDbContext.BusinessUsers"/>; the Identity
    /// row lives on the inherited <c>Users</c> DbSet
    /// (<see cref="IdentityDbContext{TUser, TRole, TKey}.Users"/>).
    /// </summary>
    private static async Task<(User Business, ApplicationUser Identity)> LoadAndAssertBothRowsAsync(
        SubmittalTrackerDbContext db,
        Guid userId)
    {
        var business = await db.BusinessUsers.FirstOrDefaultAsync(u => u.Id == userId);
        var identity = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);

        business.Should().NotBeNull("the business User row must be created");
        identity.Should().NotBeNull("the Identity row must be created");

        return (business!, identity!);
    }

    /// <summary>
    /// Minimal DI container the test needs: a DbContext against the test
    /// database, the Identity stack configured with the production password
    /// policy (mirrors <c>IdentityExtensions</c>), and the Application-layer
    /// provisioning contract.
    /// <para>
    /// Returns <see cref="ServiceProvider"/> (the concrete type) rather than
    /// <see cref="IServiceProvider"/> so callers can <c>using</c> it —
    /// <c>IServiceProvider</c> does not declare <c>Dispose()</c>, so
    /// <c>using var</c> on the interface-typed variable would not compile.
    /// </para>
    /// </summary>
    private static ServiceProvider BuildServiceProvider(TestDatabase db)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddDbContext<SubmittalTrackerDbContext>(opts =>
            opts.UseSqlServer(db.Context.Database.GetConnectionString()));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(opts =>
        {
            opts.Password.RequiredLength = 12;
            opts.Password.RequireUppercase = true;
            opts.Password.RequireLowercase = true;
            opts.Password.RequireDigit = true;
            opts.Password.RequireNonAlphanumeric = true;
            opts.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<SubmittalTrackerDbContext>()
        .AddDefaultTokenProviders();

        services.AddScoped<IUserProvisioningService, UserProvisioningService>();

        return services.BuildServiceProvider();
    }
}