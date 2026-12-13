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

// ── TEMPORARY DIAGNOSTIC ────────────────────────────────────────
using (var diagScope = app.Services.CreateScope())
{
var provider = diagScope.ServiceProvider
    .GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider>();

var statusEndpoints = provider.ActionDescriptors.Items
    .Where(a => (a.RouteValues.TryGetValue("action", out var act)
                    && string.Equals(act, "Status", StringComparison.OrdinalIgnoreCase))
             || (a.AttributeRouteInfo?.Template?.Contains("status", StringComparison.OrdinalIgnoreCase) == true))
    .ToList();

Log.Information("=== 'Status' endpoints registered: {Count} ===", statusEndpoints.Count);
foreach (var a in statusEndpoints)
{
Log.Information("  Controller={C}  Action={A}  Template={T}  Methods={M}",
    a.RouteValues.TryGetValue("controller", out var c) ? c : "?",
    a.RouteValues.TryGetValue("action", out var a2) ? a2 : "?",
    a.AttributeRouteInfo?.Template ?? "(conventional)",
    string.Join(",", a.ActionConstraints?
        .OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>()
        .SelectMany(x => x.HttpMethods) ?? Array.Empty<string>()));
}
}
// ── END DIAGNOSTIC ──────────────────────────────────────────────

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