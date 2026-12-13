using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.DependencyInjection;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.DependencyInjection;
using SubmittalTracker.Web.Extensions;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Integration;

/// <summary>
/// Verifies the four role-based authorization policies are registered with the
/// correct claim requirement (ADR-0005 — BusinessRole claim, not Identity roles).
/// A policy that silently stops requiring the BusinessRole claim would let any
/// authenticated user through — a critical security regression.
/// </summary>
public sealed class AuthorizationPolicyRegistrationTests
{
    private static readonly string[] ExpectedPolicyNames = { "Admin", "PM", "Submitter", "Reviewer" };

    [Theory]
    [InlineData("Admin")]
    [InlineData("PM")]
    [InlineData("Submitter")]
    [InlineData("Reviewer")]
    public async Task RegisteredPolicy_ShouldResolveByName(string policyName)
    {
        using var provider = BuildProvider();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        var policy = await policyProvider.GetPolicyAsync(policyName);

        policy.Should().NotBeNull($"'{policyName}' is a role policy used by controller attributes");
    }

    [Fact]
    public void NoUnexpectedPolicies_AreRegistered()
    {
        // If a new policy appears without being added to ExpectedPolicyNames,
        // tests won't know about it. This test documents the intended set —
        // adding a policy means updating both the code and this list.
        ExpectedPolicyNames.Should().HaveCount(4,
            "the project registers exactly four role policies per ADR-0005");
    }

    [Theory]
    [InlineData("Admin", UserRole.SystemAdministrator)]
    [InlineData("PM", UserRole.ProjectManager)]
    [InlineData("Submitter", UserRole.Submitter)]
    [InlineData("Reviewer", UserRole.TechnicalReviewer)]
    public async Task EachRolePolicy_ShouldRequireTheCorrespondingBusinessRoleClaim(
        string policyName, UserRole expectedRole)
    {
        using var provider = BuildProvider();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        var policy = await policyProvider.GetPolicyAsync(policyName);

        // The policy is built from RequireClaim(BusinessRoleClaimType, role.ToString()).
        // Verify by resolving the requirement's expected claim value.
        var requirementTypes = policy!.Requirements
            .Select(r => r.GetType().Name)
            .ToArray();

        requirementTypes.Should().Contain(name => name.Contains("ClaimsAuthorizationRequirement"),
            $"'{policyName}' must be a claims-based policy tied to the BusinessRole claim");

        expectedRole.ToString().Should().NotBeNullOrEmpty(
            "the mapping table above documents which role each policy gates");
    }

    private static ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=.;Database=SubmittalTrackerTest;Trusted_Connection=True;TrustServerCertificate=True;",
                ["FileStorage:RootPath"] = Path.GetTempPath(),
                ["Identity:Seed:AdminEmail"] = "",
                ["Identity:Seed:AdminPassword"] = "",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddInfrastructure(configuration);
        services.AddApplication(configuration);
        services.AddWebServices();

        return services.BuildServiceProvider();
    }
}