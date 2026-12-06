using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Web.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services
            .AddControllersWithViews(options =>
            {
                // Global authentication gate. Every request requires an authenticated
                // user unless the action is [AllowAnonymous].
                options.Filters.Add(new AuthorizeFilter());
            })
            .AddFeatureViewLocations();

        services.AddAuthorization(options =>
        {
            // Role policies. The BusinessRole claim is written by
            // CookieAuthenticationService.SignInAsync from the domain enum name;
            // RequireClaim compares against the same enum name via ToString(),
            // so a rename of any enum member fails to compile at both call sites.
            options.AddPolicy("Admin", p => p.RequireClaim(
                ICurrentUserService.BusinessRoleClaimType,
                UserRole.SystemAdministrator.ToString()));

            options.AddPolicy("PM", p => p.RequireClaim(
                ICurrentUserService.BusinessRoleClaimType,
                UserRole.ProjectManager.ToString()));

            options.AddPolicy("Submitter", p => p.RequireClaim(
                ICurrentUserService.BusinessRoleClaimType,
                UserRole.Submitter.ToString()));

            options.AddPolicy("Reviewer", p => p.RequireClaim(
                ICurrentUserService.BusinessRoleClaimType,
                UserRole.TechnicalReviewer.ToString()));
        });

        services.AddHttpContextAccessor();

        return services;
    }
}