using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.DependencyInjection;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Infrastructure.DependencyInjection;
using SubmittalTracker.Web.Extensions;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Integration;

/// <summary>
/// Verifies the composition root wires every layer — Infrastructure,
/// Application, <b>and</b> Web — without missing registrations. Uses
/// <see cref="ServiceCollection"/> directly rather than
/// <c>WebApplicationFactory</c> — startup correctness is a service-
/// registration concern, not an HTTP concern, so no server spin-up is needed.
/// <para>
/// Complements <see cref="ModuleDiscoveryTests"/> which covers Application +
/// Infrastructure only. This test adds <c>AddWebServices</c> — so it validates
/// the full three-layer composition against <c>Program.cs</c>'s real startup
/// sequence.
/// </para>
/// </summary>
public sealed class CompositionRootTests
{
    // ── Composition ─────────────────────────────────────────────────

    /// <summary>
    /// The three layer extension methods — <c>AddInfrastructure</c>,
    /// <c>AddApplication</c>, <c>AddWebServices</c> — must compose without
    /// throwing. Any registration error (missing config, duplicated service,
    /// unresolvable dependency) surfaces here, at composition-shape
    /// verification time, not at first request.
    /// </summary>
    [Fact]
    public void AllLayerExtensionMethods_ShouldComposeWithoutError()
    {
        // Step 1 — Arrange the composition call.
        var act = () => BuildServiceProvider();

        // Step 2 — Assert it composes without throwing.
        act.Should().NotThrow(
            "the composition root must build without registration errors — " +
            "any exception here would also break startup in production");
    }

    // ── Resolution ──────────────────────────────────────────────────
    //
    // Resolution proves both registration AND constructor dependency graph
    // are correct. A missing registration or an unsatisfied parameter would
    // throw here — fail-fast before runtime.

    /// <summary>
    /// Every Application-layer feature service contract must resolve from the
    /// fully-composed container. Includes the Dashboard query service (a
    /// read-only composition module with no write service).
    /// </summary>
    [Fact]
    public void Provider_ShouldResolveEveryFeatureServiceContract()
    {
        // Step 1 — Build the full composition root (all three layers).
        using var provider = BuildServiceProvider();

        // Step 2 — Assert every feature service contract resolves.
        AssertAllResolvable(provider,
            typeof(ISubmittalsService),
            typeof(IProjectsService),
            typeof(ICompaniesService),
            typeof(ISpecSectionsService),
            typeof(IUsersService),
            typeof(IDashboardQueryService));
    }

    /// <summary>
    /// Every Application-layer query service contract must resolve from the
    /// fully-composed container.
    /// </summary>
    [Fact]
    public void Provider_ShouldResolveEveryQueryContract()
    {
        // Step 1 — Build the full composition root.
        using var provider = BuildServiceProvider();

        // Step 2 — Assert every query contract resolves.
        AssertAllResolvable(provider,
            typeof(ISubmittalQueryService),
            typeof(IProjectQueryService),
            typeof(ICompanyQueryService),
            typeof(ISpecSectionQueryService),
            typeof(IUserQueryService));
    }

    /// <summary>
    /// Cross-cutting contracts — unit of work, file storage, current-user
    /// context — must resolve from the fully-composed container. These are
    /// the seams the Application layer depends on; a missing one would fail
    /// every request that touches that concern.
    /// </summary>
    [Fact]
    public void Provider_ShouldResolveCrossCuttingContracts()
    {
        // Step 1 — Build the full composition root.
        using var provider = BuildServiceProvider();

        // Step 2 — Assert every cross-cutting contract resolves.
        AssertAllResolvable(provider,
            typeof(IUnitOfWork),
            typeof(IFileStorageService),
            typeof(IFileUploadValidator),
            typeof(ICurrentUserService));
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
    /// Builds the fully-composed service provider by invoking all three layer
    /// extension methods (<c>AddInfrastructure</c>, <c>AddApplication</c>,
    /// <c>AddWebServices</c>) in <c>Program.cs</c> order.
    /// <para>
    /// The connection string points at a non-existent database — registration
    /// does not connect eagerly (EF Core is lazy), so this is fine for pure
    /// service-resolution tests.
    /// </para>
    /// <para>
    /// <c>AddWebServices</c> requires <c>AddInfrastructure</c> to run first:
    /// it registers authorization policies that need the Identity services
    /// <c>AddInfrastructure</c> (via <c>AddIdentityServices</c>) provides.
    /// The order below matches <c>Program.cs</c>'s composition sequence.
    /// </para>
    /// </summary>
    private static ServiceProvider BuildServiceProvider()
    {
        // Step 1 — Build a minimal configuration.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=.;Database=SubmittalTrackerTest;Trusted_Connection=True;TrustServerCertificate=True;",
                ["FileStorage:RootPath"] = Path.GetTempPath(),
                ["Identity:Seed:AdminEmail"] = "",
                ["Identity:Seed:AdminPassword"] = "",
            })
            .Build();

        // Step 2 — Register the composition root's layers in Program.cs order.
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddInfrastructure(configuration);
        services.AddApplication(configuration);
        services.AddWebServices();

        // Step 3 — Build the provider.
        return services.BuildServiceProvider();
    }
}