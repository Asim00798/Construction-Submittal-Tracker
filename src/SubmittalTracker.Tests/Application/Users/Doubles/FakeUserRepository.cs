using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Tests.Application.Users.Doubles;

public sealed class FakeUserRepository : IUserRepository
{
    private readonly Dictionary<Guid, User> _users = new();

    public void Seed(User user) => _users[user.Id] = user;

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default)
        => Task.FromResult(_users.GetValueOrDefault(userId));

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var vo = Email.Create(email);
        return Task.FromResult(_users.Values.FirstOrDefault(u => u.Email == vo));
    }

    public void Add(User user) => _users[user.Id] = user;

    public void Remove(User user) => _users.Remove(user.Id);
}