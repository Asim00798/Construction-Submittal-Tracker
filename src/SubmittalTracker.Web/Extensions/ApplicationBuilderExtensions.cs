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
    ///   <item>HSTS (production only) then HTTPS redirection — before static files
    ///   so asset requests are also upgraded.</item>
    ///   <item>Authentication before UserContextEnrichment (so UserId is available),
    ///   which is before Authorization (so policies can read the enriched user).</item>
    ///   <item>StatusCodePages re-executes to /Home/Status for routing 404s.</item>
    /// </list>
    /// <para>
    /// <b>No CORS middleware.</b> The application is same-origin only — all browser
    /// requests are served from the same scheme + host + port. The auth cookie is
    /// <c>SameSite=Strict</c>; enabling CORS would widen the attack surface for zero
    /// benefit. See Security Design for the pattern to add if a cross-origin SPA is
    /// introduced in a future version.
    /// </para>
    /// </summary>
    public static WebApplication UseWebPipeline(this WebApplication app)
    {
        // 1 — Correlation ID (must be first so every downstream log carries it)
        app.UseMiddleware<CorrelationIdMiddleware>();

        // 2 — Global exception handling (must be second to catch everything below)
        app.UseMiddleware<GlobalExceptionMiddleware>();

        // 3 — Serilog request completion logging
        app.UseInfrastructureLogging();

        // 4 — HTTPS enforcement.
        //   HSTS only in non-Development: pinning localhost to HTTPS via HSTS
        //   would break local debugging after the first HTTPS visit. Production
        //   gets HSTS so browsers refuse any downgrade to HTTP.
        //   HttpsRedirection runs in all environments — safe because the dev
        //   launch profile has both HTTP and HTTPS endpoints; requests on HTTP
        //   are redirected to HTTPS and the browser certificate prompt fires once.
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }
        app.UseHttpsRedirection();

        // 5 — Static files (before routing to short-circuit asset requests)
        app.UseStaticFiles();

        // 6 — Routing
        app.UseRouting();

        // 7 — Status-code re-execution (routing-level 404s → custom error page)
        app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

        // 8 — Authentication
        app.UseAuthentication();

        // 9 — User context enrichment (between auth and authz)
        app.UseMiddleware<UserContextEnrichmentMiddleware>();

        // 10 — Authorization
        app.UseAuthorization();

        // 11 — Endpoints
        app.MapControllers();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        return app;
    }
}