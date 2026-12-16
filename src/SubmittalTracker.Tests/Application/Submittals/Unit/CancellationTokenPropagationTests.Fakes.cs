using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;

namespace SubmittalTracker.Tests.Application.Submittals.Unit;

// Partial file: the two recording fakes this test class needs.
//
// Kept as part of the test class (not promoted to Application/Submittals/Doubles/)
// because they have exactly one consumer. Moving them to a shared folder would
// create a "Recording vs Fake" duplication next to FakeUnitOfWork / FakeSubmittalRepository
// that would be confusing — the shared fakes are general-purpose, these are
// instrumentation for one assertion.
//
// Split into this file per ADR-0017's "partial classes by concern" pattern so
// CancellationTokenPropagationTests.cs stays focused on tests.
public sealed partial class CancellationTokenPropagationTests
{
    /// <summary>
    /// Unit of work that records the token it receives. Captures on the entry
    /// point (<c>ExecuteInTransactionAsync</c>) because that is the first place
    /// the token crosses the transaction boundary — if it reaches this call, it
    /// reaches every operation invoked inside.
    /// </summary>
    private sealed class RecordingUnitOfWork : IUnitOfWork
    {
        public CancellationToken LastExecuteToken { get; private set; }
        public int SaveChangesCallCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            SaveChangesCallCount++;
            return Task.FromResult(1);
        }

        public async Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
        {
            LastExecuteToken = ct;

            var result = await operation(ct);
            await SaveChangesAsync(ct);
            return result;
        }
    }

    /// <summary>
    /// Repository that records the token passed to <see cref="GetByIdAsync"/>
    /// and honors it — a pre-cancelled token throws
    /// <see cref="OperationCanceledException"/> at the first use, mirroring
    /// EF Core's <c>FirstOrDefaultAsync</c> behavior where async execution
    /// observes cancellation at the first await point.
    /// </summary>
    private sealed class RecordingSubmittalRepository : ISubmittalRepository
    {
        private readonly Dictionary<Guid, Submittal> _submittals = new();

        public CancellationToken LastGetByIdToken { get; private set; }

        public void Seed(Submittal submittal) => _submittals[submittal.Id] = submittal;

        public Task<Submittal?> GetByIdAsync(Guid submittalId, CancellationToken ct = default)
        {
            LastGetByIdToken = ct;
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(_submittals.GetValueOrDefault(submittalId));
        }

        public Task<int> GetMaxSequenceAsync(
            Guid projectId, SpecSectionCode specSectionCode, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(0);
        }

        public void Add(Submittal submittal) => _submittals[submittal.Id] = submittal;

        public void Remove(Submittal submittal) => _submittals.Remove(submittal.Id);
    }
}