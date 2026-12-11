using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;

namespace SubmittalTracker.Web.Extensions;

public static class MvcBuilderExtensions
{
    /// <summary>
    /// Adds Razor view location formats for the feature-based folder structure.
    /// Covers three families of view locations:
    /// <list type="bullet">
    ///   <item><b>Feature workflow views</b> — resolved via the namespace expander
    ///   (registered below) so no per-controller format is needed.</item>
    ///   <item><b>Shared presentation</b> — <c>Shared/Views/</c> and its four
    ///   subfolders (Components, Errors, Layout, Partials).</item>
    ///   <item><b>Role navigation</b> — <c>Navigation/{Role}/_Navigation.cshtml</c>
    ///   at the Web root, referenced by <c>_Layout</c> via
    ///   <c>Html.PartialAsync("Navigation/{role}/_Navigation")</c>.</item>
    /// </list>
    /// Default MVC locations are retained as a fallback.
    /// </summary>
    public static IMvcBuilder AddFeatureViewLocations(this IMvcBuilder mvcBuilder)
    {
        mvcBuilder.AddRazorOptions(options =>
        {
            // Feature workflow views — the expander produces the correct path
            // (e.g. /Features/Companies/List/Views/Index.cshtml). This {1} format
            // is a harmless fallback that never matches in practice.
            options.ViewLocationFormats.Add("/Features/{1}/Views/{0}.cshtml");

            // Shared presentation — top-level and organized subfolders
            options.ViewLocationFormats.Add("/Shared/Views/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Components/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Errors/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Layout/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/Partials/{0}.cshtml");

            // Role navigation — Navigation/{Role}/_Navigation.cshtml at Web root.
            // Format: {0} = "Admin/_Navigation" when called as
            // Html.PartialAsync("Navigation/Admin/_Navigation").
            options.ViewLocationFormats.Add("/Navigation/{0}.cshtml");

            options.ViewLocationExpanders.Add(new FeatureWorkflowViewLocationExpander());
        });
        return mvcBuilder;
    }
}