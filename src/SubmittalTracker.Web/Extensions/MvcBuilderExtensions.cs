using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;

namespace SubmittalTracker.Web.Extensions;

public static class MvcBuilderExtensions
{
    /// <summary>
    /// Adds Razor view location formats for the feature-based folder structure.
    /// Controllers live in <c>Features/{Controller}/</c>, views live in
    /// <c>Features/{Controller}/Views/{Action}.cshtml</c>, shared partials and the
    /// layout live in <c>Shared/Views/</c>. Default MVC locations are retained.
    /// <para>
    /// Role-based controllers (SubmittalManager, SubmittalReviewer, SubmittalSubmitter)
    /// resolve to <c>Features/Submittals/Views/</c> via
    /// <see cref="RoleControllerViewLocationExpander"/> — their views live in the
    /// shared Submittals feature folder, not a per-controller folder.
    /// </para>
    /// </summary>
    public static IMvcBuilder AddFeatureViewLocations(this IMvcBuilder mvcBuilder)
    {
        mvcBuilder.AddRazorOptions(options =>
        {
            options.ViewLocationFormats.Add("/Features/{1}/Views/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/{0}.cshtml");
            options.ViewLocationExpanders.Add(new FeatureWorkflowViewLocationExpander());
        });
        return mvcBuilder;
    }
}