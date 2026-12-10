using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;

namespace SubmittalTracker.Web.Extensions;

/// <summary>
/// Derives the feature-workflow view folder from each controller's namespace.
/// Controllers in <c>SubmittalTracker.Web.Features.{Feature}.{Workflow}</c>
/// resolve views under <c>Features/{Feature}/{Workflow}/Views/</c>.
/// <para>
/// Zero maintenance: adding a controller in the correct namespace makes its
/// views resolve automatically. Renaming a namespace moves its views with it.
/// Requires that every controller's namespace matches its folder path.
/// </para>
/// </summary>
public sealed class FeatureWorkflowViewLocationExpander : IViewLocationExpander
{
    private static readonly Dictionary<string, string> Map = BuildMap();
    private const string NamespacePrefix = "SubmittalTracker.Web.Features.";

    private static Dictionary<string, string> BuildMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var assembly = typeof(FeatureWorkflowViewLocationExpander).Assembly;
        var controllerBase = typeof(ControllerBase);

        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsGenericTypeDefinition) continue;
            if (!type.Name.EndsWith("Controller", StringComparison.Ordinal)) continue;
            if (!controllerBase.IsAssignableFrom(type)) continue;

            var ns = type.Namespace;
            if (ns is null || !ns.StartsWith(NamespacePrefix, StringComparison.Ordinal)) continue;

            var featurePath = ns.Substring(NamespacePrefix.Length).Replace('.', '/');
            map[type.Name[..^"Controller".Length]] = featurePath;
        }
        return map;
    }

    public IEnumerable<string> ExpandViewLocations(
        ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        if (context.ControllerName is not null
            && Map.TryGetValue(context.ControllerName, out var featurePath))
        {
            yield return $"/Features/{featurePath}/Views/{{0}}.cshtml";
        }
        foreach (var location in viewLocations)
            yield return location;
    }

    public void PopulateValues(ViewLocationExpanderContext context) { }
}