using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Projects.Queries;

public sealed class ProjectQueryService : IProjectQueryService
{
    private readonly SubmittalTrackerDbContext _context;
    public ProjectQueryService(SubmittalTrackerDbContext context) => _context = context;

    public async Task<PagedResult<ProjectListItemDto>> ListAsync(
        ProjectListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.Projects.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(p => p.Status == filter.Status.Value);
        if (filter.MemberUserId.HasValue)
            query = query.Where(p => p.Memberships.Any(m => m.UserId == filter.MemberUserId.Value));
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = query.Where(p => p.Name.Contains(filter.SearchTerm)
                || p.Number.Contains(filter.SearchTerm));

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(p => p.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProjectListItemDto
            {
                ProjectId = p.Id,
                Number = p.Number,
                Name = p.Name,
                Status = p.Status,
                DefaultReviewPeriodDays = p.DefaultReviewPeriodDays
            })
            .ToListAsync(ct);

        return new PagedResult<ProjectListItemDto>(items, page, pageSize, total);
    }

    public async Task<ProjectDetailsDto?> GetByIdAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.Projects
            .AsNoTracking()
            .AsSplitQuery()
            .Where(p => p.Id == projectId)
            .Select(p => new ProjectDetailsDto
            {
                ProjectId = p.Id,
                Number = p.Number,
                Name = p.Name,
                Status = p.Status,
                DefaultReviewPeriodDays = p.DefaultReviewPeriodDays,
                CreatedAt = p.CreatedAt,
                SpecSectionIds = p.SpecSections.Select(s => s.SpecSectionId).ToList(),
                MemberIds = p.Memberships.Select(m => m.UserId).ToList()
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<ProjectMemberDto>> GetMembersAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await _context.Set<Domain.Projects.Entities.ProjectMembership>()
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .Join(_context.BusinessUsers, m => m.UserId, u => u.Id, (m, u) => new ProjectMemberDto
            {
                UserId = u.Id,
                DisplayName = u.DisplayName,
                Email = u.Email.Value,
                Role = u.Role,
                AddedAt = m.AddedAt
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ReviewerCandidateDto>> GetReviewerCandidatesAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await _context.BusinessUsers
            .AsNoTracking()
            .Where(u => u.Role == UserRole.TechnicalReviewer && u.Status == UserStatus.Active)
            .Where(u => _context.Set<Domain.Projects.Entities.ProjectMembership>()
                .Any(m => m.ProjectId == projectId && m.UserId == u.Id))
            .OrderBy(u => u.DisplayName)
            .Select(u => new ReviewerCandidateDto
            {
                UserId = u.Id,
                DisplayName = u.DisplayName,
                Email = u.Email.Value
            })
            .ToListAsync(ct);
    }

    public async Task<bool> IsMemberAsync(
        Guid projectId, Guid userId, CancellationToken ct = default)
    {
        return await _context.Set<Domain.Projects.Entities.ProjectMembership>()
            .AsNoTracking()
            .AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
    }
}