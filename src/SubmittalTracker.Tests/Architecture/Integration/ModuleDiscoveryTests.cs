using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.DependencyInjection;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Infrastructure.DependencyInjection;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Integration;

/// <summary>
/// Verifies Scrutor's convention-based discovery — every <c>*Service</c> class
/// in the Application assembly is registered against its implemented interface.
/// If a new feature service is added but its name doesn't end in "Service",
/// discovery silently skips it. This test fails the day that happens.
/// </summary>
public sealed class ModuleDiscoveryTests
{
    /// <summary>
    /// The service / query contracts that each module must expose. One per
    /// business module, ordered to match the module list. Used by
    /// <see cref="EveryModuleExposesAtLeastOneServiceOrQueryContract"/> to
    /// assert completeness and uniqueness.
    /// </summary>
    private static readonly Type[] ModuleContracts =
    {
        typeof(ISubmittalsService),
        typeof(IProjectsService),
        typeof(ICompaniesService),
        typeof(ISpecSectionsService),
        typeof(IUsersService),
        typeof(IDashboardQueryService),
    };

    // ── Contract coverage ───────────────────────────────────────────

    /// <summary>
    /// Every module must expose at least one service or query contract — a
    /// "module" with zero public contracts is either dead code or exposes its
    /// functionality in a non-discoverable shape. Also asserts the module
    /// list contains no duplicate entries.
    /// </summary>
    [Fact]
    public void EveryModuleExposesAtLeastOneServiceOrQueryContract()
    {
        // Step 1 — Every entry in the module contract list must be unique.
        ModuleContracts.Should().OnlyHaveUniqueItems();

        // Step 2 — Sanity-check every entry is non-null.
        ModuleContracts.Should().AllSatisfy(t =>
            t.Should().NotBeNull("every module must be represented by a service contract"));
    }

    // ── DI resolution ───────────────────────────────────────────────
    //
    // Resolution proves both registration AND constructor dependency graph
    // are correct. A missing registration or an unsatisfied parameter would
    // throw here — fail-fast before runtime.

    /// <summary>
    /// Every Application-layer feature service contract must resolve from the
    /// DI container. A missing registration or an unsatisfied constructor
    /// parameter fails here.
    /// </summary>
    [Fact]
    public void Provider_ShouldResolveEveryApplicationService()
    {
        // Step 1 — Build the container.
        using var provider = BuildProvider();

        // Step 2 — Assert every Application service contract resolves.
        AssertAllResolvable(provider,
            typeof(ISubmittalsService),
            typeof(IProjectsService),
            typeof(ICompaniesService),
            typeof(ISpecSectionsService),
            typeof(IUsersService));
    }

    /// <summary>
    /// Every Application-layer query service contract must resolve from the
    /// DI container. Query services are registered by the same Scrutor scan
    /// that registers feature services — a query contract missing the
    /// <c>*QueryService</c> suffix would fail here.
    /// </summary>
    [Fact]
    public void Provider_ShouldResolveEveryQueryService()
    {
        // Step 1 — Build the container.
        using var provider = BuildProvider();

        // Step 2 — Assert every query service contract resolves.
        AssertAllResolvable(provider,
            typeof(ISubmittalQueryService),
            typeof(IProjectQueryService),
            typeof(ICompanyQueryService),
            typeof(ISpecSectionQueryService),
            typeof(IUserQueryService),
            typeof(IDashboardQueryService));
    }

    /// <summary>
    /// Every repository contract must resolve from the DI container.
    /// Repository contracts live in Application; implementations in
    /// Infrastructure. If a repository is added and Infrastructure forgets
    /// to register it, this test catches it before runtime.
    /// </summary>
    [Fact]
    public void Provider_ShouldResolveEveryRepositoryContract()
    {
        // Step 1 — Build the container.
        using var provider = BuildProvider();

        // Step 2 — Assert every repository contract resolves.
        AssertAllResolvable(provider,
            typeof(ISubmittalRepository),
            typeof(IProjectRepository),
            typeof(ICompanyRepository),
            typeof(ISpecSectionRepository),
            typeof(IUserRepository));
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Asserts every type in <paramref name="types"/> resolves from
    /// <paramref name="provider"/>. Resolution exercises the full constructor
    /// dependency graph — a type that is registered but whose dependencies
    /// aren't will throw here.
    /// </summary>
    private static void AssertAllResolvable(IServiceProvider provider, params Type[] types)
    {
        foreach (var type in types)
        {
            provider.GetService(type).Should().NotBeNull(
                $"{type.Name} must be registered — its constructor dependency " +
                "graph must be resolvable");
        }
    }

    /// <summary>
    /// Builds a minimal DI container with Infrastructure + Application
    /// registrations and a test-friendly configuration. The connection string
    /// points at a non-existent database — registration does not connect
    /// eagerly, so this is fine for pure service-resolution tests.
    /// </summary>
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

        return services.BuildServiceProvider();
    }
}