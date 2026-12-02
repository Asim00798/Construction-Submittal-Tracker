using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Users.Queries;

public sealed class UserQueryService : IUserQueryService
{
    private readonly SubmittalTrackerDbContext _context;
    public UserQueryService(SubmittalTrackerDbContext context) => _context = context;

    public async Task<PagedResult<UserListItemDto>> ListAsync(
        UserListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.BusinessUsers.AsNoTracking().AsQueryable();

        if (filter.Role.HasValue)
            query = query.Where(u => u.Role == filter.Role.Value);
        if (filter.Status.HasValue)
            query = query.Where(u => u.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = query.Where(u => u.DisplayName.Contains(filter.SearchTerm)
                || u.Email.Value.Contains(filter.SearchTerm));

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(u => u.DisplayName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserListItemDto
            {
                UserId = u.Id,
                Email = u.Email.Value,
                DisplayName = u.DisplayName,
                Role = u.Role,
                Status = u.Status
            })
            .ToListAsync(ct);

        return new PagedResult<UserListItemDto>(items, page, pageSize, total);
    }

    public async Task<UserDetailsDto?> GetByIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.BusinessUsers
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserDetailsDto
            {
                UserId = u.Id,
                Email = u.Email.Value,
                DisplayName = u.DisplayName,
                Role = u.Role,
                Status = u.Status,
                CreatedAt = u.CreatedAt,
                DeactivatedAt = u.DeactivatedAt
            })
            .FirstOrDefaultAsync(ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default)
        => _context.Users.AsNoTracking().CountAsync(ct);
}