using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Tests.Web.Fixtures;

/// <summary>
/// Boots a fully-wired application against an isolated database and a
/// temporary file-storage root. One instance per test class (via
/// <see cref="WebTestFixture"/>) — each instance gets its own database and
/// storage directory, both dropped on dispose.
/// </summary>
public sealed class SubmittalTrackerWebFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName;
    private readonly string _fileStorageRoot;

    public SubmittalTrackerWebFactory()
    {
        _databaseName = $"SubmittalTrackerTest_{Guid.NewGuid():N}";
        _fileStorageRoot = Path.Combine(
            Path.GetTempPath(), "SubmittalTrackerTests", _databaseName);
        Directory.CreateDirectory(_fileStorageRoot);
    }

    // ── Host lifecycle ──────────────────────────────────────────────

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Step 1 — Run the host in the Test environment so appsettings.Test.json
        //          (shipped with SubmittalTracker.Web) is loaded as a source.
        builder.UseEnvironment("Test");

        // Step 2 — Override the per-instance values: unique database name,
        //          isolated storage root. The base connection string (server +
        //          credentials) is inherited from appsettings.Test.json.
        builder.ConfigureAppConfiguration((ctx, cfg) =>
        {
            var baseConn = ctx.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection was not found in configuration. " +
                    "Ensure SubmittalTracker.Web/appsettings.Test.json exists and defines it.");

            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = WithDatabase(baseConn, _databaseName),
                ["FileStorage:RootPath"] = _fileStorageRoot,
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        try
        {
            // Step 1 — Build the host.
            var host = base.CreateHost(builder);

            // Step 2 — Apply the schema.
            MigrateDatabase(host);

            return host;
        }
        catch (Exception ex)
        {
            // Wrapping here ensures any fixture failure surfaces with its
            // cause — otherwise every Web test fails in ~1ms with no message.
            throw new InvalidOperationException(
                $"SubmittalTrackerWebFactory.CreateHost failed: " +
                $"{ex.GetType().Name}: {ex.Message}", ex);
        }
    }

    private static void MigrateDatabase(IHost host)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SubmittalTrackerDbContext>();
        db.Database.Migrate();
    }

    public override async ValueTask DisposeAsync()
    {
        // Step 1 — Let the base factory tear down the host.
        await base.DisposeAsync();

        // Step 2 — Drop the test database.
        TryDropDatabase();

        // Step 3 — Delete the storage directory.
        TryDeleteStorage();
    }

    // ── Connection strings ──────────────────────────────────────────

    private static string WithDatabase(string connectionString, string databaseName)
    {
        var sb = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = databaseName,
        };
        return sb.ConnectionString;
    }

    private static string GetBaseConnectionString()
    {
        // Four `..` segments, not five — AppContext.BaseDirectory for
        // SubmittalTracker.Tests/bin/Debug/net8.0/ needs to walk up four
        // levels to reach the solution root, then descend into SubmittalTracker.Web.
        var webProjectDir = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "SubmittalTracker.Web"));

        var config = new ConfigurationBuilder()
            .SetBasePath(webProjectDir)
            .AddJsonFile("appsettings.Test.json", optional: false)
            .Build();

        return config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection not found in SubmittalTracker.Web/appsettings.Test.json.");
    }

    // ── Seeding helpers ─────────────────────────────────────────────
    //
    // All seeders are idempotent — re-seeding the same entity returns the
    // existing ID. Tests may call these freely without checking first.

    public async Task<Guid> SeedUserAsync(
        string email, string displayName, UserRole role, string password)
    {
        using var scope = Services.CreateScope();

        // Step 1 — Reuse existing user if seeded.
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var existing = await repository.GetByEmailAsync(email);
        if (existing is not null) return existing.Id;

        // Step 2 — Provision via the application's real user-creation path
        //          (creates the Identity row + business User row atomically).
        var provisioning = scope.ServiceProvider.GetRequiredService<IUserProvisioningService>();
        var user = await provisioning.CreateUserAsync(email, displayName, role, password);
        return user.Id;
    }

    public async Task<Guid> SeedCompanyAsync(string name)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SubmittalTrackerDbContext>();

        // Step 1 — Reuse existing company if seeded.
        var existing = await db.ResponsibleCompanies
            .FirstOrDefaultAsync(c => c.Name == name);
        if (existing is not null) return existing.Id;

        // Step 2 — Create and persist.
        var company = ResponsibleCompany.Create(name, CompanyType.Subcontractor);
        db.ResponsibleCompanies.Add(company);
        await db.SaveChangesAsync();
        return company.Id;
    }

    public async Task<Guid> SeedSpecSectionAsync(string code, string title)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SubmittalTrackerDbContext>();

        // Step 1 — Reuse existing spec section if seeded.
        // Compare the value object directly — EF Core applies the HasConversion
        // to both sides and produces `Code = @p0`. Accessing s.Code.Code
        // (property through a converted VO) is not translatable.
        var specCode = SpecSectionCode.Create(code);
        var existing = await db.SpecSections
            .FirstOrDefaultAsync(s => s.Code == specCode);
        if (existing is not null) return existing.Id;

        // Step 2 — Create and persist.
        var spec = SpecSection.Create(specCode, title);
        db.SpecSections.Add(spec);
        await db.SaveChangesAsync();
        return spec.Id;
    }

    public async Task<Guid> SeedProjectAsync(
        string number,
        string name,
        int reviewPeriodDays,
        IReadOnlyList<Guid> memberUserIds,
        IReadOnlyList<Guid> specSectionIds)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SubmittalTrackerDbContext>();

        // Step 1 — Reuse existing project if seeded.
        var existing = await db.Projects
            .FirstOrDefaultAsync(p => p.Number == number);
        if (existing is not null) return existing.Id;

        // Step 2 — Build the aggregate (project + members + spec selections).
        var project = BuildProject(
            number, name, reviewPeriodDays, memberUserIds, specSectionIds);

        // Step 3 — Persist.
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project.Id;
    }

    private static Project BuildProject(
        string number,
        string name,
        int reviewPeriodDays,
        IReadOnlyList<Guid> memberUserIds,
        IReadOnlyList<Guid> specSectionIds)
    {
        // The first member is treated as the creator — they seed all audit
        // fields on membership and spec-selection records.
        var now = DateTimeOffset.UtcNow;
        var creator = memberUserIds[0];

        var project = Project.Create(number, name, reviewPeriodDays);

        foreach (var userId in memberUserIds)
            project.AddMember(userId, creator, now);
        foreach (var specId in specSectionIds)
            project.SelectSpecSection(specId, creator, now);

        return project;
    }

    // ── Sign-in helper ──────────────────────────────────────────────

    public async Task<HttpClient> CreateSignedInClientAsync(string email, string password)
    {
        // Step 1 — Ensure the user is in a sign-in-able state.
        await EnsureUserCanSignInAsync(email);

        // Step 2 — Create a fresh client with its own cookie jar.
        var client = CreateAnonymousClient();

        // Step 3 — Authenticate.
        await SignInOrThrowAsync(client, email, password);

        return client;
    }

    /// <summary>
    /// Ensures the user is sign-in-able. Reactivates a deactivated user —
    /// defensive against test ordering: within-class DB sharing means a prior
    /// test's deactivation (e.g., SessionInvalidationTests) can otherwise leak
    /// into a later test in the same class. Cross-class isolation is provided
    /// by the per-class database.
    /// </summary>
    private async Task EnsureUserCanSignInAsync(string email)
    {
        using var scope = Services.CreateScope();
        var userRepo = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var existing = await userRepo.GetByEmailAsync(email);

        if (existing is null || existing.Status != UserStatus.Deactivated)
            return;

        existing.Reactivate();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await uow.SaveChangesAsync();
    }

    /// <summary>
    /// Creates a client with <c>AllowAutoRedirect = false</c> so tests can
    /// observe 302s directly (login redirect, authorization redirect to
    /// /home/status, Post-Redirect-Get target) instead of following them.
    /// </summary>
    private HttpClient CreateAnonymousClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

    private static async Task SignInOrThrowAsync(HttpClient client, string email, string password)
    {
        var signedIn = await WebTestData.TrySignInAsync(client, email, password);
        if (!signedIn)
            throw new InvalidOperationException(
                $"Sign-in failed for '{email}'. Verify the user was seeded and the password matches.");
    }

    // ── Disposal helpers ────────────────────────────────────────────

    private void TryDropDatabase()
    {
        try
        {
            // Step 1 — Connect to master.
            using var conn = new SqlConnection(
                WithDatabase(GetBaseConnectionString(), "master"));
            conn.Open();

            // Step 2 — Drop the test database if it exists.
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                $"IF DB_ID('{_databaseName}') IS NOT NULL " +
                $"BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{_databaseName}]; END";
            cmd.ExecuteNonQuery();
        }
        catch
        {
            // Non-fatal: orphan test DBs are small and harmless.
        }
    }

    private void TryDeleteStorage()
    {
        try
        {
            if (Directory.Exists(_fileStorageRoot))
                Directory.Delete(_fileStorageRoot, recursive: true);
        }
        catch
        {
            // Same rationale as TryDropDatabase.
        }
    }
}