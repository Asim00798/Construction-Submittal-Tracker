using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Web.Features.Home.Index;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

/// <summary>
/// Enforces naming conventions that keep the codebase navigable:
/// <list type="bullet">
///   <item>Controllers end with the <c>Controller</c> suffix (default MVC convention).</item>
///   <item>Controllers live under <c>SubmittalTracker.Web.Features.</c> — the
///   <see cref="SubmittalTracker.Web.Extensions.FeatureWorkflowViewLocationExpander"/>
///   derives view paths from the controller's namespace, so a controller
///   outside that prefix silently 404s its views.</item>
///   <item>Application-layer interfaces whose name contains "Query" end with
///   the <c>QueryService</c> suffix (read-contract family).</item>
/// </list>
/// </summary>
public sealed class NamingConventionTests
{
    private const string FeaturesPrefix = "SubmittalTracker.Web.Features.";

    private static readonly Assembly WebAssembly = typeof(HomeController).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ISubmittalQueryService).Assembly;

    // ── Controller naming ───────────────────────────────────────────

    [Fact]
    public void AllControllers_ShouldEndWithControllerSuffix()
    {
        // Step 1 — Get all concrete controller types from the Web assembly.
        var controllers = ControllerTypes();

        // Step 2 — Assert each ends with the Controller suffix.
        foreach (var type in controllers)
        {
            type.Name.Should().EndWith("Controller",
                $"{type.FullName} derives from Controller and must follow the naming convention");
        }
    }

    [Fact]
    public void AllControllers_ShouldLiveUnderFeaturesNamespace()
    {
        // Step 1 — Get all concrete controller types.
        var controllers = ControllerTypes();

        // Step 2 — Assert each lives under the Features namespace. The
        //          FeatureWorkflowViewLocationExpander derives view paths
        //          from the controller's namespace — a controller outside
        //          FeaturesPrefix silently breaks view resolution.
        foreach (var type in controllers)
        {
            type.Namespace.Should().StartWith(FeaturesPrefix,
                $"{type.FullName} must live under {FeaturesPrefix}{{Feature}}.{{Workflow}} " +
                "for the view expander to find its views");
        }
    }

    // ── Application contract naming ─────────────────────────────────

    [Fact]
    public void AllApplicationInterfacesEndingInQuery_ShouldEndInQueryService()
    {
        // Step 1 — Get the Application-layer interfaces whose name contains
        //          "Query" — the read-contract family.
        var queryInterfaces = QueryNamedInterfaces();

        // Step 2 — Assert each follows the QueryService naming pattern.
        //          If a new read contract is added with a different suffix,
        //          this test fails — surfacing the drift before consumers
        //          grow dependent on it.
        foreach (var type in queryInterfaces)
        {
            type.Name.Should().EndWith("QueryService",
                $"{type.FullName} is a read contract and must follow the QueryService naming pattern");
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// All concrete (non-abstract) classes in the Web assembly that derive
    /// from <see cref="Controller"/>.
    /// </summary>
    private static Type[] ControllerTypes() =>
        WebAssembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .Where(t => typeof(Controller).IsAssignableFrom(t))
            .ToArray();

    /// <summary>
    /// All interfaces in the Application assembly whose name contains
    /// "Query" — the read-contract family that must end with
    /// <c>QueryService</c>.
    /// <para>
    /// (The previous version of this test filtered out a type named
    /// <c>IQueryable</c> with a comment about "safety" — but no such type
    /// exists in the Application assembly. <c>IQueryable&lt;T&gt;</c> lives
    /// in the BCL; the filter was dead code. Removed.)
    /// </para>
    /// </summary>
    private static Type[] QueryNamedInterfaces() =>
        ApplicationAssembly.GetTypes()
            .Where(t => t.IsInterface)
            .Where(t => t.Name.Contains("Query", StringComparison.Ordinal))
            .ToArray();
}