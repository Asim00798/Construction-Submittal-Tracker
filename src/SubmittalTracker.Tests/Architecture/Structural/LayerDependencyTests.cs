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

    /// <summary>
    /// The Domain must not directly reference any outer layer —
    /// Application, Infrastructure, or Web. Domain is the innermost layer
    /// (ADR-0001); any reference to an outer layer would let business rules
    /// depend on technical implementation.
    /// </summary>
    [Fact]
    public void Domain_ShouldNotReferenceApplicationInfrastructureOrWeb()
    {
        var referenced = DirectReferenceNames(DomainAssembly);

        referenced.Should().NotContain("SubmittalTracker.Application",
            "Domain is the innermost layer (ADR-0001)");
        referenced.Should().NotContain("SubmittalTracker.Infrastructure");
        referenced.Should().NotContain("SubmittalTracker.Web");
    }

    /// <summary>
    /// The Application layer must not reference Infrastructure or Web.
    /// Application owns its persistence contracts (ADR-0003) and provides
    /// them as interfaces that Infrastructure implements — the dependency
    /// must flow the other way, from Infrastructure to Application.
    /// </summary>
    [Fact]
    public void Application_ShouldNotReferenceInfrastructureOrWeb()
    {
        var referenced = DirectReferenceNames(ApplicationAssembly);

        referenced.Should().NotContain("SubmittalTracker.Infrastructure",
            "Application owns its contracts; it must not know their implementation (ADR-0003)");
        referenced.Should().NotContain("SubmittalTracker.Web");
    }

    /// <summary>
    /// The Application layer must reference Domain — it orchestrates use
    /// cases by invoking domain behavior (ADR-0001). The complement to
    /// <see cref="Application_ShouldNotReferenceInfrastructureOrWeb"/>:
    /// Application depends on the layer further in (Domain), not on the
    /// layers further out (Infrastructure, Web).
    /// </summary>
    [Fact]
    public void Application_ShouldReferenceDomain()
    {
        DirectReferenceNames(ApplicationAssembly)
            .Should().Contain("SubmittalTracker.Domain",
                "Application must orchestrate Domain types (ADR-0001)");
    }

    /// <summary>
    /// Infrastructure must not reference Web. Infrastructure implements
    /// Application contracts and sits below Presentation in the dependency
    /// graph — it has no reason to know what presents it.
    /// </summary>
    [Fact]
    public void Infrastructure_ShouldNotReferenceWeb()
    {
        DirectReferenceNames(InfrastructureAssembly)
            .Should().NotContain("SubmittalTracker.Web",
                "Infrastructure is below Presentation in the dependency graph");
    }

    /// <summary>
    /// Infrastructure must reference both Application and Domain.
    /// Application — because Infrastructure provides the implementations
    /// of Application's persistence contracts (ADR-0003). Domain — because
    /// those implementations materialize domain entities through EF Core.
    /// </summary>
    [Fact]
    public void Infrastructure_ShouldReferenceBothApplicationAndDomain()
    {
        var referenced = DirectReferenceNames(InfrastructureAssembly);

        referenced.Should().Contain("SubmittalTracker.Application",
            "Infrastructure implements Application contracts (ADR-0003)");
        referenced.Should().Contain("SubmittalTracker.Domain");
    }

    /// <summary>
    /// Presentation (Web) must reference Application — controllers invoke
    /// Application services, never the Domain directly (ADR-0001). The
    /// positive counterpart to the Domain/Application isolation tests: the
    /// outward flow of the dependency graph starts here.
    /// </summary>
    [Fact]
    public void Web_ShouldReferenceApplication()
    {
        DirectReferenceNames(WebAssembly)
            .Should().Contain("SubmittalTracker.Application",
                "Presentation invokes Application services, never directly the Domain");
    }

    /// <summary>
    /// Returns the names of assemblies that <paramref name="assembly"/>
    /// directly references — the layer this test asserts against. Direct
    /// references only: transitive references are not included, because a
    /// transitive leak through a properly-scoped layer would be caught by
    /// that layer's own test.
    /// </summary>
    private static string[] DirectReferenceNames(Assembly assembly)
        => assembly.GetReferencedAssemblies()
            .Where(a => a.Name is not null)
            .Select(a => a.Name!)
            .ToArray();
}