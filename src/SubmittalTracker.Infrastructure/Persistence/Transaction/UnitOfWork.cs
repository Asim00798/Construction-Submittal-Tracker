using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Transaction;

/// <summary>
/// Unit-of-work implementation over SubmittalTrackerDbContext.
/// SaveChangesAsync commits all pending changes in the current scope.
/// ExecuteInTransactionAsync runs the supplied operation within an explicit
/// transaction and commits automatically on success.
/// </summary>
/// <remarks>
/// Persistence-layer exceptions are translated to Application-layer exceptions:
/// <list type="bullet">
///   <item><c>DbUpdateConcurrencyException</c> (rowversion mismatch) → <see cref="ConcurrencyConflictException"/> (HTTP 409)</item>
///   <item><c>DbUpdateException</c> with SQL 2601/2627 (unique-constraint violation) → <see cref="ConflictException"/> (HTTP 409)</item>
/// </list>
/// All other exceptions propagate unchanged (mapped to 500 by the global handler).
/// <para>
/// Transient-failure retry is intentionally NOT layered on top of the transaction here.
/// EF Core's <c>CreateExecutionStrategy().ExecuteAsync(...)</c> re-invokes the entire
/// lambda on failure, which would re-run <c>operation(ct)</c> — including any entity
/// construction — producing duplicates. Application services that need retry semantics
/// should either be idempotent or handle the exception at the HTTP layer. A richer
/// retry mechanism can be added in Phase 13 alongside operational observability.
/// </para>
/// <para>
/// <b>Cancellation semantics:</b> rollback runs with <see cref="CancellationToken.None"/>.
/// Passing the (possibly cancelled) caller token would cause <c>RollbackAsync</c> to
/// throw <c>OperationCanceledException</c> before the rollback executes — leaving the
/// transaction open and masking the original exception with a secondary one. Rollback
/// is cleanup; it must complete regardless of the application's cancellation state.
/// </para>
/// </remarks>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly SubmittalTrackerDbContext _context;

    public UnitOfWork(SubmittalTrackerDbContext context) => _context = context;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => SaveWithTranslationAsync(ct);

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct = default)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await SaveWithTranslationAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch
        {
            // Rollback runs with CancellationToken.None — see the XML remark above.
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    // ── Exception translation ───────────────────────────────────────

    private async Task<int> SaveWithTranslationAsync(CancellationToken ct)
    {
        try
        {
            return await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "The record was modified by another user. Reload and retry.", ex);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException(
                "The operation conflicts with an existing record. " +
                "This can happen when two users create the same resource concurrently. " +
                "Please retry.", ex);
        }
    }

    /// <summary>
    /// SQL Server unique-constraint violation codes:
    ///   2601 = duplicate key in a unique index
    ///   2627 = unique constraint (PK or UNIQUE) violation
    /// </summary>
    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
        => ex.InnerException is SqlException sql
           && (sql.Number == 2601 || sql.Number == 2627);
}