using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Razor;
using SubmittalTracker.Web.Extensions;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Unit;

/// <summary>
/// Tests the reflection-based view-location expander that maps each controller
/// to its feature-workflow view folder. The expander is the mechanism that
/// makes the workflow-slice architecture work without per-controller view
/// registration — if it breaks, every workflow's views 404 simultaneously.
/// </summary>
public sealed class FeatureWorkflowViewLocationExpanderTests
{
    private static readonly FeatureWorkflowViewLocationExpander Expander = new();

    [Fact]
    public void ExpandViewLocations_ForCompaniesListController_ReturnsCompaniesListFolder()
    {
        var result = ExpandFor("CompaniesList");

        result.Should().Contain("/Features/Companies/List/Views/{0}.cshtml");
    }

    [Fact]
    public void ExpandViewLocations_ForSubmittalRecordDecisionController_ReturnsRecordDecisionFolder()
    {
        // The most deeply-nested workflow — verifies multi-segment paths.
        var result = ExpandFor("SubmittalRecordDecision");

        result.Should().Contain("/Features/Submittals/RecordDecision/Views/{0}.cshtml");
    }

    [Fact]
    public void ExpandViewLocations_ForHomeController_ReturnsHomeIndexFolder()
    {
        var result = ExpandFor("Home");

        result.Should().Contain("/Features/Home/Index/Views/{0}.cshtml");
    }

    [Fact]
    public void ExpandViewLocations_ForUnknownController_ReturnsOnlyDefaultLocations()
    {
        // A controller that isn't in the expander's map (e.g., one outside
        // Features/) gets the default locations only — no custom path added.
        var result = ExpandFor("UnknownController");

        result.Should().NotContainMatch("*/Features/*/Views/*.cshtml");
    }

    [Fact]
    public void ExpandViewLocations_AlwaysAppendsFallbackLocations()
    {
        // The default locations must remain — they're the safety net that lets
        // shared partials (_Layout, _StatusBadge, etc.) resolve when the
        // workflow-specific folder doesn't contain them.
        var result = ExpandFor("CompaniesList");

        result.Should().HaveCountGreaterThan(1,
            "the expander prepends its feature path but must not discard the defaults");
    }

    private static IReadOnlyList<string> ExpandFor(string controllerName)
    {
        var context = BuildContext(controllerName);
        return Expander.ExpandViewLocations(context, DefaultViewLocations()).ToList();
    }

    private static ViewLocationExpanderContext BuildContext(string controllerName)
    {
        // The expander reads only ControllerName; the other context values are
        // not used. Passing empty placeholders keeps the test honest about that.
        return new ViewLocationExpanderContext(
            actionContext: null!,
            viewName: "Index",
            controllerName: controllerName,
            areaName: null,
            pageName: null,
            isMainPage: true);
    }

    private static IEnumerable<string> DefaultViewLocations()
    {
        // Mirrors the defaults MVC ships with. Any non-empty set works — the
        // expander must append to whatever the framework provides.
        yield return "/Views/{1}/{0}.cshtml";
        yield return "/Views/Shared/{0}.cshtml";
    }
}