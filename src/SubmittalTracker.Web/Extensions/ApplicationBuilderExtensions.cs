using SubmittalTracker.Infrastructure.Logging;
using SubmittalTracker.Web.Middleware;

namespace SubmittalTracker.Web.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Configures the HTTP pipeline. Order is significant:
    /// <list type="bullet">
    ///   <item>CorrelationId before everything (so all downstream logs carry it).</item>
    ///   <item>GlobalException after correlation (so exception logs have correlation ID).</item>
    ///   <item>Serilog request logging after exception (so completion logs are emitted).</item>
    ///   <item>UserContextEnrichment after authentication (so UserId is populated).</item>
    ///   <item>StatusCodePages re-executes to /Home/NotFound for routing 404s.</item>
    /// </list>
    /// </summary>
    public static WebApplication UseWebPipeline(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseInfrastructureLogging();

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();

        app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

        app.UseAuthentication();
        app.UseMiddleware<UserContextEnrichmentMiddleware>();
        app.UseAuthorization();

        app.MapControllers();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        return app;
    }
}