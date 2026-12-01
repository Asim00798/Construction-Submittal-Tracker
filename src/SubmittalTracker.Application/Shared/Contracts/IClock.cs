namespace SubmittalTracker.Application.Shared.Contracts;

/// <summary>
/// Abstraction over the system clock. All Application-layer time reads go through
/// this contract; nothing in Application calls <c>DateTimeOffset.UtcNow</c> directly.
/// Per ADR-0003, the contract is owned by Application and implemented in
/// Infrastructure (<c>Infrastructure/Time/</c>).
/// </summary>
public interface IClock
{
    /// <summary>
    /// Current instant in UTC. Offset metadata is always +00:00.
    /// Prefer this over <see cref="DateTimeOffset.UtcNow"/> in Application code.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}