using Serilog;
using SubmittalTracker.Application.DependencyInjection;
using SubmittalTracker.Infrastructure.DependencyInjection;
using SubmittalTracker.Infrastructure.Logging;
using SubmittalTracker.Infrastructure.Security.Identity.Services;
using SubmittalTracker.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Serilog must be configured before any other registration so startup logs
// (DI validation, seeding) are captured by the configured sinks.
builder.AddInfrastructureLogging();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddWebServices();

var app = builder.Build();

app.UseWebPipeline();

try
{
    // Startup tasks. Migrations are applied manually before deployment
    // (`dotnet ef database update`); only seeding runs here. Inside the try
    // block so seed failures reach the Serilog fatal handler and the flush
    // in `finally` still runs.
    using (var scope = app.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync();
    }

    Log.Information("Starting {App}", "SubmittalTracker.Web");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}