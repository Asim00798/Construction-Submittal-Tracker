using SubmittalTracker.Application.Users.Contracts;

namespace SubmittalTracker.Tests.Application.Users.Doubles;

public sealed class FakeUserSessionManager : IUserSessionManager
{
    public List<Guid> InvalidatedUserIds { get; } = new();
    public int SignOutCallCount { get; private set; }
    public Exception? ThrowOnInvalidate { get; set; }

    public Task SignOutAsync()
    {
        SignOutCallCount++;
        return Task.CompletedTask;
    }

    public Task InvalidateAllAsync(Guid userId, CancellationToken ct = default)
    {
        InvalidatedUserIds.Add(userId);
        if (ThrowOnInvalidate is not null) throw ThrowOnInvalidate;
        return Task.CompletedTask;
    }
}