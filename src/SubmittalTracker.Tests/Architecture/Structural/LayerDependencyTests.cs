using System.Reflection;
using FluentAssertions;
using SubmittalTracker.Application.Submittals.Services;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Web.Features.Home.Index;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

/// <summary>
/// Enforces ADR-0001 — inward dependency direction. Each layer may reference
/// only the layers further in. Tests check DIRECT assembly references via
/// <see cref="Assembly.GetReferencedAssemblies"/>, which is the strongest
/// possible check: it catches transitive leaks through public types.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(Submittal).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(SubmittalsService).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(SubmittalTrackerDbContext).Assembly;
    private static readonly Assembly WebAssembly = typeof(HomeController).Assembly;

    [Fact]
    public void Domain_ShouldNotReferenceApplicationInfrastructureOrWeb()
    {
        var referenced = DirectReferenceNames(DomainAssembly);

        referenced.Should().NotContain("SubmittalTracker.Application",
            "Domain is the innermost layer (ADR-0001)");
        referenced.Should().NotContain("SubmittalTracker.Infrastructure");
        referenced.Should().NotContain("SubmittalTracker.Web");
    }

    [Fact]
    public void Application_ShouldNotReferenceInfrastructureOrWeb()
    {
        var referenced = DirectReferenceNames(ApplicationAssembly);

        referenced.Should().NotContain("SubmittalTracker.Infrastructure",
            "Application owns its contracts; it must not know their implementation (ADR-0003)");
        referenced.Should().NotContain("SubmittalTracker.Web");
    }

    [Fact]
    public void Application_ShouldReferenceDomain()
    {
        DirectReferenceNames(ApplicationAssembly)
            .Should().Contain("SubmittalTracker.Domain",
                "Application must orchestrate Domain types (ADR-0001)");
    }

    [Fact]
    public void Infrastructure_ShouldNotReferenceWeb()
    {
        DirectReferenceNames(InfrastructureAssembly)
            .Should().NotContain("SubmittalTracker.Web",
                "Infrastructure is below Presentation in the dependency graph");
    }

    [Fact]
    public void Infrastructure_ShouldReferenceBothApplicationAndDomain()
    {
        var referenced = DirectReferenceNames(InfrastructureAssembly);

        referenced.Should().Contain("SubmittalTracker.Application",
            "Infrastructure implements Application contracts (ADR-0003)");
        referenced.Should().Contain("SubmittalTracker.Domain");
    }

    [Fact]
    public void Web_ShouldReferenceApplication()
    {
        DirectReferenceNames(WebAssembly)
            .Should().Contain("SubmittalTracker.Application",
                "Presentation invokes Application services, never directly the Domain");
    }

    private static string[] DirectReferenceNames(Assembly assembly)
        => assembly.GetReferencedAssemblies()
            .Where(a => a.Name is not null)
            .Select(a => a.Name!)
            .ToArray();
}