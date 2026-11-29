namespace SubmittalTracker.Application.Shared.Contracts;

public interface IUnitOfWork
{
    /// <summary>Commits all pending changes staged in the current request scope.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Runs <paramref name="operation"/> inside an explicit transaction and commits on success.
    /// <paramref name="operation"/> should not call <see cref="SaveChangesAsync"/>; the wrapper does.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct = default);
}