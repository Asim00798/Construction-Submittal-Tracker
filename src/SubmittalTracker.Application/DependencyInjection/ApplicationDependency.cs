using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SubmittalTracker.Application.DependencyInjection
{
    public static class ApplicationDependency
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddApplicationServices(typeof(ApplicationDependency).Assembly);

            return services;
        }
    }
}
