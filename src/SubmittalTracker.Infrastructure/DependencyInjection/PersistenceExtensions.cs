using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Persistence.Transaction;

namespace SubmittalTracker.Infrastructure.DependencyInjection;

public static class PersistenceExtensions
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Set it in appsettings.json, user-secrets, or an environment variable.");

        services.AddDbContext<SubmittalTrackerDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(SubmittalTrackerDbContext).Assembly.FullName);

                // NOTE: EnableRetryOnFailure is intentionally NOT enabled here.
                //
                // EF Core's SqlServerRetryingExecutionStrategy refuses user-initiated
                // transactions (Database.BeginTransactionAsync) unless the entire operation
                // is wrapped in CreateExecutionStrategy().ExecuteAsync(...). UnitOfWork and
                // UserProvisioningService both use BeginTransactionAsync directly, and the
                // operation lambdas they wrap are not idempotent (Project.Create, Submittal.Create,
                // User.Create all mutate entity state). Wrapping them in a retry strategy would
                // re-invoke the constructors on transient failure and produce duplicate entities.
                //
                // Transient-failure resilience is deferred to Phase 13 (Operational Concerns)
                // alongside proper idempotency design. See UnitOfWork XML doc for detail.
                sql.CommandTimeout(30);
            });

            // Interceptors are registered as IInterceptor in PersistenceInterceptorsExtension.
            // Resolving them here (scoped) ensures per-request instances pick up the
            // current HttpContext for BaseEntityAuditInterceptor.
            options.AddInterceptors(sp.GetServices<IInterceptor>());
        });

        // UnitOfWork doesn't match the *Repository / *QueryService pattern that
        // RepositoriesAutoRegistrationsExtension scans for, so it's registered explicitly.
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}