using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SubmittalTracker.Application.Shared.Contracts;

namespace SubmittalTracker.Infrastructure.Time;

public static class TimeExtension
{
    /// <summary>
    /// Registers <see cref="IClock"/> with the <see cref="SystemClock"/> implementation,
    /// bound to the <see cref="ClockOptions"/> section. Called from
    /// InfrastructureDependency as part of the composition root.
    /// </summary>
    public static IServiceCollection AddClock(
        this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        return services;
    }
}