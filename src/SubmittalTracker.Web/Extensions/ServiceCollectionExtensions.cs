using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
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
                options.Filters.Add(new AuthorizeFilter());
            })
            .AddFeatureViewLocations();

        services.AddAuthorization(options =>
        {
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

        services.ConfigureApplicationCookie(options =>
        {
            options.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddHttpContextAccessor();

        return services;
    }
}