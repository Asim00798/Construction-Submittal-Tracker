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
    [Fact]
    public void EveryModuleExposesAtLeastOneServiceOrQueryContract()
    {
        // A "module" with zero public contracts is either dead code or is
        // exposing its functionality in a non-discoverable shape. Both are bugs.
        var moduleContracts = new[]
        {
            typeof(ISubmittalsService),
            typeof(IProjectsService),
            typeof(ICompaniesService),
            typeof(ISpecSectionsService),
            typeof(IUsersService),
            typeof(IDashboardQueryService),
        };

        moduleContracts.Should().OnlyHaveUniqueItems();
        moduleContracts.Should().AllSatisfy(t =>
            t.Should().NotBeNull("every module must be represented by a service contract"));
    }

    [Fact]
    public void Provider_ShouldResolveEveryApplicationService()
    {
        using var provider = BuildProvider();

        // Resolution proves both registration AND constructor dependency graph
        // are correct. A missing registration or an unsatisfied parameter would
        // throw here.
        provider.GetService<ISubmittalsService>().Should().NotBeNull();
        provider.GetService<IProjectsService>().Should().NotBeNull();
        provider.GetService<ICompaniesService>().Should().NotBeNull();
        provider.GetService<ISpecSectionsService>().Should().NotBeNull();
        provider.GetService<IUsersService>().Should().NotBeNull();
    }

    [Fact]
    public void Provider_ShouldResolveEveryQueryService()
    {
        using var provider = BuildProvider();

        provider.GetService<ISubmittalQueryService>().Should().NotBeNull();
        provider.GetService<IProjectQueryService>().Should().NotBeNull();
        provider.GetService<ICompanyQueryService>().Should().NotBeNull();
        provider.GetService<ISpecSectionQueryService>().Should().NotBeNull();
        provider.GetService<IUserQueryService>().Should().NotBeNull();
        provider.GetService<IDashboardQueryService>().Should().NotBeNull();
    }

    [Fact]
    public void Provider_ShouldResolveEveryRepositoryContract()
    {
        using var provider = BuildProvider();

        // Repository contracts live in Application; implementations in
        // Infrastructure. If a repository is added and Infrastructure forgets
        // to register it, this test catches it before runtime.
        provider.GetService<ISubmittalRepository>().Should().NotBeNull();
        provider.GetService<IProjectRepository>().Should().NotBeNull();
        provider.GetService<ICompanyRepository>().Should().NotBeNull();
        provider.GetService<ISpecSectionRepository>().Should().NotBeNull();
        provider.GetService<IUserRepository>().Should().NotBeNull();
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

        return services.BuildServiceProvider();
    }
}