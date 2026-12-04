using Microsoft.AspNetCore.Builder;
using Serilog;

namespace SubmittalTracker.Infrastructure.Logging;

public static class LoggingExtensions
{
    /// <summary>
    /// Serilog startup configuration. Called from Program.cs <b>before</b>
    /// <c>builder.Services.AddInfrastructure(...)</c> so that early startup logs
    /// (DI validation, migration, seeding) also flow through Serilog.
    /// </summary>
    public static WebApplicationBuilder AddInfrastructureLogging(this WebApplicationBuilder builder)
    {
        var appName = builder.Configuration["App:Name"] ?? "SubmittalTracker.Web";
        var environment = builder.Environment.EnvironmentName;
        var version = builder.Configuration["App:Version"] ?? "1.0.0";
        var machineName = Environment.MachineName;

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("AppName", appName)
            .Enrich.WithProperty("Environment", environment)
            .Enrich.WithProperty("Version", version)
            .Enrich.WithProperty("MachineName", machineName)
            .CreateLogger();

        builder.Host.UseSerilog();

        return builder;
    }

    /// <summary>
    /// Adds Serilog's request-completion logging. Ordering: must run after
    /// <c>CorrelationIdMiddleware</c> (so correlation scope is active) and
    /// before <c>UseAuthentication()</c> (so the HTTP wrapper encloses auth).
    /// <para>
    /// The completion log is enriched with request-scoped diagnostics that
    /// aren't already on the LogContext scope: host, scheme, remote IP.
    /// UserId is added later by <c>UserContextEnrichmentMiddleware</c> via
    /// <c>IDiagnosticContext.Set</c> and appears on the completion line
    /// automatically.
    /// </para>
    /// </summary>
    public static WebApplication UseInfrastructureLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";

            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
                diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
                diagnosticContext.Set("RemoteIpAddress",
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            };
        });

        return app;
    }
}