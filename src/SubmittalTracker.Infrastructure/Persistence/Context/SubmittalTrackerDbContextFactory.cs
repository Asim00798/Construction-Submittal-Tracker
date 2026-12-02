using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SubmittalTracker.Infrastructure.Persistence.Context;

/// <summary>
/// Design-time factory for EF Core migrations.
/// Reads the connection string from the environment or from the Web project's appsettings.
/// </summary>
public sealed class SubmittalTrackerDbContextFactory : IDesignTimeDbContextFactory<SubmittalTrackerDbContext>
{
    public SubmittalTrackerDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        var options = new DbContextOptionsBuilder<SubmittalTrackerDbContext>()
            .UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(SubmittalTrackerDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(3);
            })
            .Options;

        return new SubmittalTrackerDbContext(options);
    }
}