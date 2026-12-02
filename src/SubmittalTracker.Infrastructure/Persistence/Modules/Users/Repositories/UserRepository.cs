using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Users.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly SubmittalTrackerDbContext _context;
    public UserRepository(SubmittalTrackerDbContext context) => _context = context;

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default)
    => _context.BusinessUsers.FirstOrDefaultAsync(u => u.Id == userId, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var vo = Email.Create(email);
        return _context.BusinessUsers.FirstOrDefaultAsync(u => u.Email == vo, ct);
    }

    public void Add(User user) => _context.BusinessUsers.Add(user);
    public void Remove(User user) => _context.BusinessUsers.Remove(user);
}