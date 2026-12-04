
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace SubmittalTracker.Infrastructure.DependencyInjection
{
    public static class QueryServicesAutoRegistrationsExtension
    {
        /// <summary>
        ///     Registers all repository classes and the generic repository in the dependency injection container.
        /// </summary>
        /// <param name="services">The service collection to add the repositories to.</param>
        /// <param name="infrastructureAssembly">The assembly containing the repository implementations.</param>
        /// <returns>The updated service collection.</returns>

        public static IServiceCollection AddQueryServices(
            this IServiceCollection services,
            Assembly infrastructureAssembly)
        {
            // Register all concrete repository classes as their interfaces
            services.Scan(scan => scan
                .FromAssemblies(infrastructureAssembly)
                .AddClasses(classes => classes
                    .Where(type => type.Name.EndsWith("QueryService") && !type.IsGenericTypeDefinition))
                .AsImplementedInterfaces()
                .WithScopedLifetime());

            return services;
        }
    }
}
