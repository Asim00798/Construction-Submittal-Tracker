using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using SubmittalTracker.Application.Submittals.Internal;

namespace SubmittalTracker.Application.DependencyInjection;

public static class ApplicationServicesAutoRegistrationsExtension
{
    /// <summary>
    /// Registers every <c>*Service</c> class in the Application assembly against
    /// its implemented interface(s).
    /// <para>
    /// <see cref="SubmittalNumberGenerator"/> doesn't follow the <c>*Service</c> suffix
    /// and is registered explicitly. Filter intentionally does <b>not</b> widen to
    /// include <c>*Generator</c> / <c>*Helper</c> — the suffix rule is a deliberate
    /// gate that keeps accidental helpers from being auto-registered as scoped services.
    /// </para>
    /// </summary>
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        Assembly applicationAssembly)
    {
        services.Scan(scan => scan
            .FromAssemblies(applicationAssembly)
            .AddClasses(classes => classes
                .Where(type =>
                    type.Name.EndsWith("Service")
                    && !type.IsAbstract
                    && !type.IsInterface
                    && !type.IsGenericTypeDefinition))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.AddScoped<SubmittalNumberGenerator>();

        return services;
    }
}