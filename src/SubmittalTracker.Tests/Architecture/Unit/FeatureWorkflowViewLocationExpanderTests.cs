using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Routing;
using SubmittalTracker.Web.Extensions;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Unit;

/// <summary>
/// Tests the reflection-based <see cref="FeatureWorkflowViewLocationExpander"/>
/// — the mechanism that maps each controller to its feature-workflow view folder
/// (per the Web Layer Architecture Design). The expander derives the path from
/// the controller's namespace, so a controller in the wrong namespace would 404
/// its views at runtime. These tests pin the expander's contract: for a
/// recognized controller, prepend <c>/Features/{Feature}/{Workflow}/Views/{0}.cshtml</c>;
/// for an unknown controller, return only the default view locations.
/// </summary>
public sealed class FeatureWorkflowViewLocationExpanderTests
{
    private static readonly FeatureWorkflowViewLocationExpander Expander = new();

    // ── Known controllers — feature path prepended ──────────────────

    [Fact]
    public void ExpandViewLocations_ForCompaniesListController_ReturnsCompaniesListFolder()
    {
        var result = ExpandFor("CompaniesList");
        result.Should().Contain("/Features/Companies/List/Views/{0}.cshtml");
    }

    [Fact]
    public void ExpandViewLocations_ForSubmittalRecordDecisionController_ReturnsRecordDecisionFolder()
    {
        var result = ExpandFor("SubmittalRecordDecision");
        result.Should().Contain("/Features/Submittals/RecordDecision/Views/{0}.cshtml");
    }

    [Fact]
    public void ExpandViewLocations_ForHomeController_ReturnsHomeIndexFolder()
    {
        var result = ExpandFor("Home");
        result.Should().Contain("/Features/Home/Index/Views/{0}.cshtml");
    }

    // ── Unknown controllers — no feature path ───────────────────────

    [Fact]
    public void ExpandViewLocations_ForUnknownController_ReturnsOnlyDefaultLocations()
    {
        var result = ExpandFor("UnknownController");
        result.Should().NotContainMatch("*/Features/*/Views/*.cshtml");
    }

    // ── Always — fallback locations preserved ───────────────────────

    [Fact]
    public void ExpandViewLocations_AlwaysAppendsFallbackLocations()
    {
        var result = ExpandFor("CompaniesList");
        result.Should().HaveCountGreaterThan(1);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Invokes the expander for the given controller against the standard
    /// default view locations, returning the expanded list. Mirrors the call
    /// site in <c>MvcBuilderExtensions.AddFeatureViewLocations</c> —
    /// <c>ExpandViewLocations(context, defaultLocations)</c>.
    /// </summary>
    private static IReadOnlyList<string> ExpandFor(string controllerName)
    {
        var context = BuildContext(controllerName);
        return Expander.ExpandViewLocations(context, DefaultViewLocations).ToList();
    }

    /// <summary>
    /// Builds the <see cref="ViewLocationExpanderContext"/> the expander reads.
    /// Only <c>ControllerName</c> is consulted by the expander — the other
    /// context values are placeholders. <c>ActionContext</c> is constructed
    /// with real objects (not <c>null!</c>) because the
    /// <see cref="ViewLocationExpanderContext"/> constructor validates
    /// non-null on it and throws <see cref="ArgumentNullException"/> otherwise.
    /// </summary>
    private static ViewLocationExpanderContext BuildContext(string controllerName)
    {
        return new ViewLocationExpanderContext(
            actionContext: new ActionContext(
                new DefaultHttpContext(),
                new RouteData(),
                new ActionDescriptor()),
            viewName: "Index",
            controllerName: controllerName,
            areaName: null,
            pageName: null,
            isMainPage: true);
    }

    /// <summary>
    /// The two default MVC view locations the expander must always append
    /// after its feature path (so shared partials like <c>_Layout</c>,
    /// <c>_StatusBadge</c> resolve). Mirrors the framework's default set.
    /// </summary>
    private static readonly string[] DefaultViewLocations =
    {
        "/Views/{1}/{0}.cshtml",
        "/Views/Shared/{0}.cshtml",
    };
}