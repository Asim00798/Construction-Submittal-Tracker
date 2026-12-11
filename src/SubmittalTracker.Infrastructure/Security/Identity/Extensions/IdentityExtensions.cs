using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Infrastructure.Security.Identity.Services;

namespace SubmittalTracker.Infrastructure.Security.Identity.Extensions;

public static class IdentityExtensions
{
    public static IServiceCollection AddIdentityServices(this IServiceCollection services)
    {
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                // Password policy — Security Design §3.3
                options.Password.RequiredLength = 12;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 1;

                // Lockout policy — Security Design §3.4
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;

                // User identity
                options.User.RequireUniqueEmail = true;

                // Sign-in
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedAccount = false;
                options.SignIn.RequireConfirmedPhoneNumber = false;
            })
            .AddEntityFrameworkStores<SubmittalTrackerDbContext>()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<BusinessRoleClaimsPrincipalFactory>();

        // Application contracts implemented by Infrastructure
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IUserProvisioningService, UserProvisioningService>();
        services.AddScoped<IdentitySeeder>();

        return services;
    }
}