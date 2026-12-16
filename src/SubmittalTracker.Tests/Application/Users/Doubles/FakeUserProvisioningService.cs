using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Tests.Application.Users.Doubles;

public sealed class FakeUserProvisioningService : IUserProvisioningService
{
    public Exception? ThrowOnCreate { get; set; }
    public User? Created { get; private set; }

    public Task<User> CreateUserAsync(
        string email, string displayName, UserRole role, string initialPassword, CancellationToken ct = default)
    {
        if (ThrowOnCreate is not null) throw ThrowOnCreate;

        Created = User.Create(email, displayName, role);
        return Task.FromResult(Created);
    }
}