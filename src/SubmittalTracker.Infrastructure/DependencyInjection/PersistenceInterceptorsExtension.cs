using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Infrastructure.Persistence.Interceptors;

namespace SubmittalTracker.Infrastructure.DependencyInjection;

public static class PersistenceInterceptorsExtension
{
    /// <summary>
    /// Registers EF Core interceptors consumed by <c>SubmittalTrackerDbContext</c> via
    /// <c>options.AddInterceptors(sp.GetServices&lt;IInterceptor&gt;())</c>.
    /// <para>
    /// Both are scoped to match the DbContext's lifetime. A scoped interceptor gets a
    /// fresh instance per request, which is required for <see cref="BaseEntityAuditInterceptor"/>
    /// because it reads the current user's identity from <see cref="IHttpContextAccessor"/>
    /// at the moment of SaveChanges.
    /// </para>
    /// </summary>
    public static IServiceCollection AddPersistenceInterceptors(this IServiceCollection services)
    {
        services.AddScoped<IInterceptor, BaseEntityAuditInterceptor>();
        services.AddScoped<IInterceptor, LoggingInterceptor>();

        return services;
    }
}