using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Infrastructure.FileStorage.Extensions;
using SubmittalTracker.Infrastructure.Logging;
using SubmittalTracker.Infrastructure.Security.CookieAuthentication.Extensions;
using SubmittalTracker.Infrastructure.Security.Identity.Extensions;
using SubmittalTracker.Infrastructure.Time;

namespace SubmittalTracker.Infrastructure.DependencyInjection;

public static class InfrastructureDependency
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Time — IClock
        services.AddClock();

        // Persistence (DbContext, UnitOfWork, interceptors)
        services.AddPersistence(configuration);
        services.AddPersistenceInterceptors();

        // Repositories and QueryServices — Infrastructure-owned implementations of
        // the Application-owned contracts. Both scan the Infrastructure assembly for
        // classes whose names end with "Repository" / "QueryService".
        services.AddRepositories(typeof(InfrastructureDependency).Assembly);
        services.AddQueryServices(typeof(InfrastructureDependency).Assembly);

        // Security (Identity, CurrentUserService, UserProvisioningService, CookieAuth, SessionManager)
        services.AddIdentityServices();
        services.AddCookieAuthentication();

        // File storage (IFileStorageService -> LocalFileStorageService)
        services.AddFileStorage(configuration);

        // Logging — request-scoped ambient context. Serilog config is applied on the
        // builder via AddInfrastructureLogging; this registration is the IAppContext
        // implementation only.
        services.AddHttpContextAccessor();
        services.AddScoped<IAppContext, ApplicationContext>();

        return services;
    }
}