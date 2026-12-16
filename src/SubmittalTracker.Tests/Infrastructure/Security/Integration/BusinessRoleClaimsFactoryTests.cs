using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Infrastructure.Security.Identity.Services;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Security.Integration;

/// <summary>
/// Verifies the custom <see cref="BusinessRoleClaimsPrincipalFactory"/> emits
/// the BusinessRole claim — without it, every [Authorize(Policy="...")] check
/// fails after a password change (RefreshSignInAsync rebuilds the principal
/// through this factory).
/// </summary>
public sealed class BusinessRoleClaimsFactoryTests
{
    [Fact]
    public async Task GenerateClaims_EmitsBusinessRoleClaim()
    {
        // Step 1 — Seed a user via the production provisioning flow. The flow
        //          creates both rows (AspNetUsers + business Users) with the
        //          same Id — the claims factory relies on that shared Id to
        //          resolve the business role.
        await using var db = await TestDatabase.CreateAsync();
        using var provider = BuildServiceProvider(db);
        using var scope = provider.CreateScope();
        var identityUser = await ProvisionUserAsync(scope.ServiceProvider);

        // Step 2 — Invoke the claims factory for that user. Identity does the
        //          same on every sign-in and on RefreshSignInAsync (the flow
        //          password change goes through).
        var principal = await GeneratePrincipalAsync(scope.ServiceProvider, identityUser);

        // Step 3 — Assert the principal carries the BusinessRole claim.
        AssertBusinessRoleClaim(principal, expectedRole: UserRole.TechnicalReviewer);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Provisions a user via <see cref="IUserProvisioningService"/> — the
    /// production flow that creates both the Identity row (AspNetUsers) and
    /// the business User row with the same Id in one transaction. Returns
    /// the resulting Identity user, which is what the claims factory takes
    /// as input.
    /// </summary>
    private static async Task<ApplicationUser> ProvisionUserAsync(IServiceProvider services)
    {
        // Step 1 — Create the user via the Application-layer contract.
        var provisioning = services.GetRequiredService<IUserProvisioningService>();
        var businessUser = await provisioning.CreateUserAsync(
            email: "role@test.local",
            displayName: "Role Test",
            role: UserRole.TechnicalReviewer,
            initialPassword: "RoleTestP@ss12");

        // Step 2 — Fetch the Identity row that provisioning created alongside
        //          the business row (same Id).
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var identityUser = await userManager.FindByIdAsync(businessUser.Id.ToString());

        identityUser.Should().NotBeNull(
            "provisioning creates the Identity row and the business row with the same Id");
        return identityUser!;
    }

    /// <summary>
    /// Resolves the registered <see cref="IUserClaimsPrincipalFactory{TUser}"/>
    /// (the production factory — BusinessRoleClaimsPrincipalFactory) and
    /// invokes it for the given Identity user.
    /// </summary>
    private static async Task<ClaimsPrincipal> GeneratePrincipalAsync(
        IServiceProvider services, ApplicationUser identityUser)
    {
        var factory = services.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();
        return await factory.CreateAsync(identityUser);
    }

    /// <summary>
    /// Asserts the principal carries the BusinessRole claim with the expected
    /// value. Authorization policies read this claim via
    /// <see cref="ICurrentUserService.BusinessRoleClaimType"/>.
    /// </summary>
    private static void AssertBusinessRoleClaim(ClaimsPrincipal principal, UserRole expectedRole)
    {
        principal.FindFirst(ICurrentUserService.BusinessRoleClaimType)?.Value
            .Should().Be(expectedRole.ToString(),
                "the custom claims factory must emit the BusinessRole claim so " +
                "authorization policies can read it");
    }

    /// <summary>
    /// Minimal DI container the test needs: a DbContext against the test
    /// database, the Identity stack with the custom claims factory (the
    /// subject under test), and the Application-layer provisioning contract
    /// used to seed the test's user.
    /// </summary>
    private static ServiceProvider BuildServiceProvider(TestDatabase db)
    {
        var services = new ServiceCollection();

        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddDbContext<SubmittalTrackerDbContext>(opts =>
            opts.UseSqlServer(db.Context.Database.GetConnectionString()));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<SubmittalTrackerDbContext>()
            .AddClaimsPrincipalFactory<BusinessRoleClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

        services.AddScoped<IUserProvisioningService, UserProvisioningService>();

        return services.BuildServiceProvider();
    }
}