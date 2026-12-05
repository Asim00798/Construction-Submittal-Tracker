using Serilog;
using SubmittalTracker.Application.DependencyInjection;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Services;
using SubmittalTracker.Infrastructure.DependencyInjection;
using SubmittalTracker.Infrastructure.Logging;
using SubmittalTracker.Infrastructure.Security.Identity.Services;
using SubmittalTracker.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Serilog must be configured before any other registration so startup logs
// (DI validation, seeding) are captured by the configured sinks.
builder.AddInfrastructureLogging();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplicationServices(typeof(IUsersService).Assembly);
builder.Services.AddWebServices();

var app = builder.Build();

app.UseWebPipeline();

// Startup tasks. Migrations are applied manually before deployment
// (`dotnet ef database update`); only seeding runs here.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync();
}

try
{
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