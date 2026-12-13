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
/// Verifies the composition root wires every layer without missing registrations.
/// Uses <see cref="ServiceCollection"/> directly rather than
/// <c>WebApplicationFactory</c> — startup correctness is a service-registration
/// concern, not an HTTP concern, so no server spin-up is needed.
/// </summary>
public sealed class CompositionRootTests
{
    [Fact]
    public void AllLayerExtensionMethods_ShouldComposeWithoutError()
    {
        // If any extension method throws during registration — missing config,
        // duplicated service, unresolvable dependency — the test fails here.
        var act = () => BuildServiceProvider();

        act.Should().NotThrow();
    }

    [Fact]
    public void Provider_ShouldResolveEveryFeatureServiceContract()
    {
        using var provider = BuildServiceProvider();

        provider.GetService<ISubmittalsService>().Should().NotBeNull();
        provider.GetService<IProjectsService>().Should().NotBeNull();
        provider.GetService<ICompaniesService>().Should().NotBeNull();
        provider.GetService<ISpecSectionsService>().Should().NotBeNull();
        provider.GetService<IUsersService>().Should().NotBeNull();
        provider.GetService<IDashboardQueryService>().Should().NotBeNull();
    }

    [Fact]
    public void Provider_ShouldResolveEveryQueryContract()
    {
        using var provider = BuildServiceProvider();

        provider.GetService<ISubmittalQueryService>().Should().NotBeNull();
        provider.GetService<IProjectQueryService>().Should().NotBeNull();
        provider.GetService<ICompanyQueryService>().Should().NotBeNull();
        provider.GetService<ISpecSectionQueryService>().Should().NotBeNull();
        provider.GetService<IUserQueryService>().Should().NotBeNull();
    }

    [Fact]
    public void Provider_ShouldResolveCrossCuttingContracts()
    {
        using var provider = BuildServiceProvider();

        provider.GetService<IUnitOfWork>().Should().NotBeNull();
        provider.GetService<IFileStorageService>().Should().NotBeNull();
        provider.GetService<IFileUploadValidator>().Should().NotBeNull();
        provider.GetService<ICurrentUserService>().Should().NotBeNull();
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                // Minimal config to satisfy startup reads. No connection is
                // opened during registration — EF Core connects lazily.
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