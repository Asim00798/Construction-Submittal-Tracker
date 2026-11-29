namespace SubmittalTracker.Application.Shared.Exceptions;

/// <summary>
/// A concurrent update was detected during save (optimistic concurrency token mismatch).
/// Surfaced by Infrastructure; propagated by Application; mapped to HTTP 409 by Presentation.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message) : base(message) { }
    public ConcurrencyConflictException(string message, Exception inner) : base(message, inner) { }
}