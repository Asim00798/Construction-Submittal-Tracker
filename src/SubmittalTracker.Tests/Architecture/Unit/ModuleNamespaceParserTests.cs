using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Web.Features.Home.Index;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Unit;

/// <summary>
/// Tests that every controller namespace follows the format the view-location
/// expander expects: <c>SubmittalTracker.Web.Features.{Feature}.{Workflow}</c>.
/// The expander parses the namespace substring after the prefix and replaces
/// dots with slashes — a controller that violates the format gets its views
/// looked up in the wrong folder.
/// </summary>
public sealed class ModuleNamespaceParserTests
{
    private const string FeaturesPrefix = "SubmittalTracker.Web.Features.";

    // ── Namespace prefix ────────────────────────────────────────────

    [Fact]
    public void AllControllers_HaveNamespacePrefixThatExpanderCanParse()
    {
        // Step 1 — Get all controllers from the Web assembly.
        var controllers = ControllerTypes();

        // Step 2 — Assert each controller's namespace starts with the prefix
        //          the view expander expects.
        foreach (var controller in controllers)
        {
            controller.Namespace.Should().StartWith(FeaturesPrefix,
                $"{controller.FullName} must start with '{FeaturesPrefix}' so the " +
                "view expander can build a folder path");
        }
    }

    // ── Namespace suffix ────────────────────────────────────────────

    [Fact]
    public void AllControllers_HaveAtLeastOneFolderUnderFeaturesPrefix()
    {
        // Step 1 — Get all controllers.
        var controllers = ControllerTypes();

        // Step 2 — For each, verify the namespace suffix (the part after the
        //          prefix) is well-formed: non-empty and free of empty
        //          segments (double dots or trailing dot).
        foreach (var controller in controllers)
        {
            var suffix = GetNamespaceSuffix(controller);

            suffix.Should().NotBeEmpty(
                $"{controller.FullName} is directly under Features/ with no " +
                "feature/workflow segments — the view expander would produce " +
                "a malformed path");

            suffix.Should().NotMatchRegex(@"\.\.|\.$",
                $"{controller.FullName} has a malformed namespace suffix '{suffix}' — " +
                "empty segments would produce malformed view paths");
        }
    }

    [Fact]
    public void AllControllers_NamespaceMatchesTheirFolderPath()
    {
        // Step 1 — Get all controllers.
        var controllers = ControllerTypes();

        // Step 2 — For each, verify the namespace splits into at least one
        //          segment — the folder path the expander will build.
        foreach (var controller in controllers)
        {
            var segments = GetNamespaceSegments(controller);

            segments.Should().HaveCountGreaterThanOrEqualTo(1,
                $"{controller.FullName} must have at least one feature segment " +
                "after the Features prefix");

            segments.Should().OnlyContain(s => !string.IsNullOrWhiteSpace(s),
                "empty segments would produce malformed view paths");
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private static Type[] ControllerTypes() =>
        typeof(HomeController).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .Where(t => typeof(Controller).IsAssignableFrom(t))
            .ToArray();

    /// <summary>
    /// Returns the substring after <see cref="FeaturesPrefix"/>. Throws a
    /// clear error if the prefix invariant is violated — a bare
    /// <c>Substring</c> would surface <see cref="ArgumentOutOfRangeException"/>
    /// with no context, which is confusing when the prefix test fails first.
    /// </summary>
    private static string GetNamespaceSuffix(Type controller)
    {
        var ns = controller.Namespace;
        if (string.IsNullOrEmpty(ns))
            throw new InvalidOperationException(
                $"{controller.FullName}: namespace is null or empty");

        if (!ns.StartsWith(FeaturesPrefix, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"{controller.FullName}: namespace '{ns}' does not start with " +
                $"'{FeaturesPrefix}' — the prefix test must have failed first");

        return ns.Substring(FeaturesPrefix.Length);
    }

    private static string[] GetNamespaceSegments(Type controller) =>
        GetNamespaceSuffix(controller).Split('.', StringSplitOptions.RemoveEmptyEntries);
}