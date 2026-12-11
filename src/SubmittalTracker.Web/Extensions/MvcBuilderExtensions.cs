using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;

namespace SubmittalTracker.Web.Extensions;

public static class MvcBuilderExtensions
{
    /// <summary>
    /// Adds Razor view location formats for the feature-based folder structure.
    /// Shared partials, layout, error views, and validation scripts live in
    /// subfolders under <c>Shared/Views/</c> and must be registered here so
    /// <c>Html.PartialAsync("_Name")</c> resolves without a full path. Default MVC
    /// locations are retained.
    /// </summary>
    public static IMvcBuilder AddFeatureViewLocations(this IMvcBuilder mvcBuilder)
    {
        mvcBuilder.AddRazorOptions(options =>
        {
            // Feature workflow views — resolved via the namespace expander (below)
            options.ViewLocationFormats.Add("/Features/{1}/Views/{0}.cshtml");

            // Shared views — top-level and organized subfolders
            options.ViewLocationFormats.Add("/Shared/Views/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Components/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Partials/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Errors/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Layout/{0}.cshtml");

            options.ViewLocationExpanders.Add(new FeatureWorkflowViewLocationExpander());
        });
        return mvcBuilder;
    }
}