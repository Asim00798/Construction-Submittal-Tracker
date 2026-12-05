using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace SubmittalTracker.Web.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services
            .AddControllersWithViews(options =>
            {
                // Global authentication gate: every request requires an authenticated
                // user unless the action is marked [AllowAnonymous].
                // Authorization decisions are made inside Application services.
                options.Filters.Add(new AuthorizeFilter());
            })
            .AddFeatureViewLocations();

        // Required for [Authorize] and the global AuthorizeFilter. No policies are
        // registered — the default policy (require authenticated user) is the only one.
        services.AddAuthorization();

        services.AddHttpContextAccessor();

        return services;
    }
}