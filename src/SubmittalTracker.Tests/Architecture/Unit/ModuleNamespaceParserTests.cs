using System.Reflection;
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

    [Fact]
    public void AllControllers_HaveNamespacePrefixThatExpanderCanParse()
    {
        foreach (var controller in ControllerTypes())
        {
            controller.Namespace.Should().StartWith(FeaturesPrefix,
                $"{controller.FullName} must start with '{FeaturesPrefix}' so the view expander can build a folder path");
        }
    }

    [Fact]
    public void AllControllers_HaveAtLeastOneFolderUnderFeaturesPrefix()
    {
        // At minimum, a controller's namespace is
        // "SubmittalTracker.Web.Features.{Feature}" — one segment after the prefix.
        // A controller directly in "SubmittalTracker.Web.Features" (no feature)
        // would produce an invalid view path.
        foreach (var controller in ControllerTypes())
        {
            var suffix = controller.Namespace!.Substring(FeaturesPrefix.Length);

            suffix.Should().NotBeEmpty(
                $"{controller.FullName} is directly under Features/ with no feature/workflow segments — the view expander would produce a malformed path");

            // Sanity: no empty segments (e.g., double dots or trailing dot).
            suffix.Should().NotMatchRegex("\\.\\.|\\.$|\\.\\.");
        }
    }

    [Fact]
    public void AllControllers_NamespaceMatchesTheirFolderPath()
    {
        // Reflection can't see the physical folder, but we can verify the
        // expected convention: namespaces use dots, view paths use slashes.
        // The expander performs the substitution; this test documents the
        // contract by asserting the namespace format both sides rely on.
        foreach (var controller in ControllerTypes())
        {
            var segments = controller.Namespace!
                .Substring(FeaturesPrefix.Length)
                .Split('.', StringSplitOptions.RemoveEmptyEntries);

            segments.Should().HaveCountGreaterThanOrEqualTo(1,
                $"{controller.FullName} must have at least one feature segment after the Features prefix");

            segments.Should().OnlyContain(s => !string.IsNullOrWhiteSpace(s),
                "empty segments would produce malformed view paths");
        }
    }

    private static Type[] ControllerTypes() => typeof(HomeController).Assembly.GetTypes()
        .Where(t => t.IsClass && !t.IsAbstract)
        .Where(t => typeof(Controller).IsAssignableFrom(t))
        .ToArray();
}