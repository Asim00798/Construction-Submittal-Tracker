using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Application.Users.Contracts;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    void Add(User user);
    void Remove(User user);
}