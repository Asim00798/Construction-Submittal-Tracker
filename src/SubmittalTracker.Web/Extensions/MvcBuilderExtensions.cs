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
    /// </summary>
    public static IMvcBuilder AddFeatureViewLocations(this IMvcBuilder mvcBuilder)
    {
        mvcBuilder.AddRazorOptions(options =>
        {
            options.ViewLocationFormats.Add("/Features/{1}/Views/{0}.cshtml");
            options.ViewLocationFormats.Add("/Shared/Views/{0}.cshtml");
        });
        return mvcBuilder;
    }
}