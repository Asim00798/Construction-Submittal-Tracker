using SubmittalTracker.Application.Shared.Contracts;

namespace SubmittalTracker.Tests.Application.Shared.Doubles;

/// <summary>
/// Controllable clock for Application tests. Tests set <see cref="UtcNow"/>
/// to a known instant so DateTime-driven behavior (Return-By computation,
/// overdue checks) is deterministic.
/// </summary>
public sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset? initial = null)
    {
        UtcNow = initial ?? new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    }

    public DateTimeOffset UtcNow { get; set; }

    public DateOnly Today => DateOnly.FromDateTime(UtcNow.UtcDateTime);
}