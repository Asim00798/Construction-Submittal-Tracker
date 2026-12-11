using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
                // All actions require authentication by default; [AllowAnonymous]
                // overrides per action where needed (login, home, error pages).
                options.Filters.Add(new AuthorizeFilter());

                // All state-changing HTTP verbs validate the anti-forgery token
                // by default — a forgotten attribute on any future POST action
                // is no longer a CSRF vulnerability.
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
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
            // Match the actual route — there is no AccountController; the account
            // feature is split into AccountLoginController and
            // AccountChangePasswordController. Pointing LoginPath at the real route
            // restores the default redirect-to-login behavior for unauthenticated
            // requests (previously overridden to 403, which was user-hostile for
            // expired sessions).
            options.LoginPath = "/account/login";
            options.AccessDeniedPath = "/home/status?code=403";
        });

        services.AddHttpContextAccessor();

        return services;
    }
}