using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Infrastructure.Security.CookieAuthentication.Services;

namespace SubmittalTracker.Infrastructure.Security.CookieAuthentication.Extensions;

public static class CookieAuthenticationExtension
{
    public static IServiceCollection AddCookieAuthentication(this IServiceCollection services)
    {
        // Cookie configuration — Security Design §3.2
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Name = ".SubmittalTracker.Auth";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.SlidingExpiration = true;

            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";

            // Standard Identity security-stamp validation (default 30 min).
            // Rotate the security stamp on deactivation to invalidate active sessions
            // within the validation interval.
        });

        // Reduce stamp validation interval to 5 minutes so deactivation propagates faster.
        // Trade-off: 1 indexed PK lookup per authenticated request per 5-min window.
        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(5);
        });

        services.AddScoped<CookieAuthenticationService>();
        services.AddScoped<IUserSessionManager>(sp =>
        sp.GetRequiredService<CookieAuthenticationService>());

        return services;
    }
}