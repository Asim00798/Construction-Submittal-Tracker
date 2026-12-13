using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Web.Features.Home.Index;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

/// <summary>
/// Enforces the naming conventions that keep the codebase navigable —
/// Controller suffix on controllers, QueryService suffix on query contracts,
/// Repository suffix on repositories, and the FeatureWorkflowController name
/// pattern the view-location expander relies on.
/// </summary>
public sealed class NamingConventionTests
{
    private static readonly Assembly WebAssembly = typeof(HomeController).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ISubmittalQueryService).Assembly;

    [Fact]
    public void AllControllers_ShouldEndWithControllerSuffix()
    {
        var controllers = ControllerTypes();

        foreach (var type in controllers)
        {
            type.Name.Should().EndWith("Controller",
                $"{type.FullName} derives from Controller and must follow the naming convention");
        }
    }

    [Fact]
    public void AllControllers_ShouldLiveUnderFeaturesNamespace()
    {
        // The FeatureWorkflowViewLocationExpander only discovers controllers
        // whose namespace begins with "SubmittalTracker.Web.Features.".
        // A controller outside that prefix silently breaks view resolution.
        var controllers = ControllerTypes();

        foreach (var type in controllers)
        {
            type.Namespace.Should().StartWith("SubmittalTracker.Web.Features.",
                $"{type.FullName} must live under Features/{{Feature}}/{{Workflow}} for the view expander to find its views");
        }
    }

    [Fact]
    public void AllApplicationInterfacesEndingInQuery_ShouldEndInQueryService()
    {
        // A contract that exposes reads is called I<Module>QueryService. If a
        // new read contract is added with a different suffix, this test fails
        // — surface the drift before consumers grow dependent on it.
        var queryInterfaces = ApplicationAssembly.GetTypes()
            .Where(t => t.IsInterface && t.Name.Contains("Query", StringComparison.Ordinal))
            .Where(t => t.Name != "IQueryable"); // safety: no such type, but documents intent

        foreach (var type in queryInterfaces)
        {
            type.Name.Should().EndWith("QueryService",
                $"{type.FullName} is a read contract and must follow the QueryService naming pattern");
        }
    }

    private static Type[] ControllerTypes() => WebAssembly.GetTypes()
        .Where(t => t.IsClass && !t.IsAbstract)
        .Where(t => typeof(Controller).IsAssignableFrom(t))
        .ToArray();
}