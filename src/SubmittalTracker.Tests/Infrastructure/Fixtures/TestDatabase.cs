using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Tests.Infrastructure.Fixtures;

/// <summary>
/// Creates a fully-migrated <see cref="SubmittalTrackerDbContext"/> against a
/// unique database per instance. Each call to <see cref="CreateAsync"/> gets a
/// fresh schema — tests cannot interfere with each other's data. The database
/// is dropped on <see cref="DisposeAsync"/>.
/// <para>
/// Connects to the same SQL Server instance that <c>WebTestFixture</c> uses
/// (via <c>appsettings.Test.json</c>): <c>Server=.</c> with <c>sa</c>
/// credentials. Using the regular SQL Server instance rather than LocalDB
/// avoids the per-instance spin-up cost that caused connection timeouts under
/// parallel test runs.
/// </para>
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _databaseName;

    private TestDatabase(string databaseName, SubmittalTrackerDbContext context)
    {
        _databaseName = databaseName;
        Context = context;
    }

    public SubmittalTrackerDbContext Context { get; }

    // ── Creation ────────────────────────────────────────────────────

    /// <summary>
    /// Creates a fresh database, applies all migrations, and returns the
    /// ready-to-use <see cref="TestDatabase"/>. The database is dropped on
    /// <see cref="DisposeAsync"/>.
    /// </summary>
    public static async Task<TestDatabase> CreateAsync()
    {
        // Step 1 — Generate a unique database name (GUID suffix guarantees no
        //          collision across parallel test classes).
        var databaseName = $"SubmittalTrackerTest_{Guid.NewGuid():N}";

        // Step 2 — Build a DbContext pointed at that database.
        var context = BuildContext(databaseName);

        // Step 3 — Apply migrations (schema + seed data).
        await context.Database.MigrateAsync();

        return new TestDatabase(databaseName, context);
    }

    /// <summary>
    /// Creates a second DbContext against the same database — used to test
    /// concurrency scenarios where two trackers must observe the same rows.
    /// </summary>
    public SubmittalTrackerDbContext NewContext() => BuildContext(_databaseName);

    // ── Disposal ────────────────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        // Step 1 — Dispose the primary DbContext (releases its connection).
        await Context.DisposeAsync();

        // Step 2 — Drop the test database (best-effort; failure is non-fatal).
        await TryDropDatabaseAsync();
    }

    // ── DbContext factory ───────────────────────────────────────────

    private static SubmittalTrackerDbContext BuildContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<SubmittalTrackerDbContext>()
            .UseSqlServer(BuildConnectionString(databaseName))
            .Options;

        return new SubmittalTrackerDbContext(options);
    }

    // ── Connection strings ──────────────────────────────────────────

    /// <summary>
    /// Builds a SQL Server connection string for the given database. Shared by
    /// <see cref="BuildContext"/> and <see cref="TryDropDatabaseAsync"/> —
    /// the drop path connects to <c>master</c> on the same SQL Server instance
    /// so it can kick any lingering sessions and issue the DROP.
    /// <para>
    /// Matches the connection pattern in <c>appsettings.Test.json</c> —
    /// <c>Server=.</c> (the default local SQL Server instance) with
    /// <c>sa</c> credentials. Using the always-on SQL Server instance rather
    /// than LocalDB eliminates the per-instance spin-up cost and the
    /// contention that produced connection timeouts during parallel test runs.
    /// </para>
    /// </summary>
    private static string BuildConnectionString(string databaseName) =>
        $"Server=.;Database={databaseName};User Id=sa;Password=123456;" +
        "TrustServerCertificate=True;MultipleActiveResultSets=true";

    // ── Database drop ───────────────────────────────────────────────

    /// <summary>
    /// Drops the per-instance test database. Connects to <c>master</c> (the
    /// test database itself may still have a connection from a leaked
    /// DbContext), forces single-user mode to disconnect remaining sessions,
    /// then drops. Any failure is swallowed — orphan test databases are small
    /// and harmless; making disposal fail would only produce confusing
    /// test-runner errors.
    /// </summary>
    private async Task TryDropDatabaseAsync()
    {
        try
        {
            // Step 1 — Connect to master on the same SQL Server instance.
            await using var conn = new SqlConnection(BuildConnectionString("master"));
            await conn.OpenAsync();

            // Step 2 — Force-close any remaining connections and drop.
            await using var cmd = conn.CreateCommand();
            cmd.CommandText =
                $"IF DB_ID('{_databaseName}') IS NOT NULL " +
                $"BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{_databaseName}]; END";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Non-fatal: orphan test DBs are small and harmless.
        }
    }
}