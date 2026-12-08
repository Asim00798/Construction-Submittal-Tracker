using Microsoft.AspNetCore.Mvc.Razor;

namespace SubmittalTracker.Web.Extensions;

/// <summary>
/// Maps role-based controller names to their shared feature folder.
/// <para>
/// The Submittals feature is split into four role-scoped controllers
/// (<see cref="Features.Submittals.Controllers.SubmittalsController"/>,
/// SubmittalManager, SubmittalReviewer, SubmittalSubmitter), but all views live
/// under <c>Features/Submittals/Views/</c>. The default view location uses the
/// controller name for {1}, which would resolve role-based controllers to
/// non-existent folders. This expander adds the correct location for those three
/// role controllers only.
/// </para>
/// </summary>
public sealed class RoleControllerViewLocationExpander : IViewLocationExpander
{
    private static readonly HashSet<string> SubmittalRoleControllers =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "SubmittalManager",
            "SubmittalReviewer",
            "SubmittalSubmitter"
        };

    public IEnumerable<string> ExpandViewLocations(
        ViewLocationExpanderContext context,
        IEnumerable<string> viewLocations)
    {
        if (context.ControllerName is not null
            && SubmittalRoleControllers.Contains(context.ControllerName))
        {
            yield return "/Features/Submittals/Views/{0}.cshtml";
        }

        foreach (var location in viewLocations)
        {
            yield return location;
        }
    }

    public void PopulateValues(ViewLocationExpanderContext context)
    {
        // No cache-busting values needed — controller-to-folder mapping is static.
    }
}