using SubmittalTracker.Application.Shared.Contracts;

namespace SubmittalTracker.Tests.Application.Shared.Doubles;

/// <summary>
/// No-op unit of work that records commit calls. <see cref="ExecuteInTransactionAsync{T}"/>
/// invokes the operation then records a save — matching the real implementation's
/// success path without an actual transaction.
/// </summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }
    public bool TransactionRolledBack { get; private set; }
    public Exception? ExceptionToThrowOnSave { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;

        if (ExceptionToThrowOnSave is not null)
            throw ExceptionToThrowOnSave;

        return Task.FromResult(1);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
    {
        try
        {
            var result = await operation(ct);
            await SaveChangesAsync(ct);
            return result;
        }
        catch
        {
            TransactionRolledBack = true;
            throw;
        }
    }
}