using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Projects.Queries;

public sealed class ProjectQueryService : IProjectQueryService
{
    private readonly SubmittalTrackerDbContext _context;

    public ProjectQueryService(SubmittalTrackerDbContext context) => _context = context;

    // ══════════════════════════════════════════════════════════════
    // ListAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<PagedResult<ProjectListItemDto>> ListAsync(
        ProjectListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(filter);
        var total = await query.CountAsync(ct);
        var items = await ProjectPageAsync(query, page, pageSize, ct);

        return new PagedResult<ProjectListItemDto>(items, page, pageSize, total);
    }

    /// <summary>
    /// Applies the optional Status, MemberUserId, and SearchTerm filters to the
    /// project query.
    /// </summary>
    private IQueryable<Project> BuildFilteredQuery(ProjectListFilter filter)
    {
        var query = _context.Projects.AsNoTracking();

        if (filter.Status.HasValue)
            query = ApplyStatusFilter(query, filter.Status.Value);
        if (filter.MemberUserId.HasValue)
            query = ApplyMembershipFilter(query, filter.MemberUserId.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = ApplySearchFilter(query, filter.SearchTerm);

        return query;
    }

    /// <summary>Scopes the query to projects with the given status.</summary>
    private static IQueryable<Project> ApplyStatusFilter(
        IQueryable<Project> query, ProjectStatus status)
    {
        return query.Where(p => p.Status == status);
    }

    /// <summary>
    /// Scopes the query to projects the given user is a member of. Used by the
    /// PM/Submitter/Reviewer list scoping and by Admin-scope filters.
    /// </summary>
    private static IQueryable<Project> ApplyMembershipFilter(
        IQueryable<Project> query, Guid userId)
    {
        return query.Where(p => p.Memberships.Any(m => m.UserId == userId));
    }

    /// <summary>Free-text search across project Name and Number.</summary>
    private static IQueryable<Project> ApplySearchFilter(
        IQueryable<Project> query, string term)
    {
        return query.Where(p => p.Name.Contains(term) || p.Number.Contains(term));
    }

    /// <summary>
    /// Applies number-ordering, pagination, and the list-item projection to a
    /// filtered query.
    /// </summary>
    private static Task<List<ProjectListItemDto>> ProjectPageAsync(
        IQueryable<Project> query, int page, int pageSize, CancellationToken ct)
    {
        return query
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
    }

    // ══════════════════════════════════════════════════════════════
    // GetByIdAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<ProjectDetailsDto?> GetByIdAsync(Guid projectId, CancellationToken ct = default)
    {
        return await BuildDetailsQuery(projectId).FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Builds the details projection for a single project, including its selected
    /// spec-section IDs and its member IDs.
    /// </summary>
    private IQueryable<ProjectDetailsDto> BuildDetailsQuery(Guid projectId)
    {
        return _context.Projects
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
            });
    }

    // ══════════════════════════════════════════════════════════════
    // GetMembersAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<ProjectMemberDto>> GetMembersAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await BuildMembersQuery(projectId).ToListAsync(ct);
    }

    /// <summary>
    /// Builds the member-list projection: joins <see cref="ProjectMembership"/> rows
    /// to the corresponding <see cref="User"/> rows to surface display name, email,
    /// and role alongside the membership audit fields.
    /// </summary>
    private IQueryable<ProjectMemberDto> BuildMembersQuery(Guid projectId)
    {
        return _context.Set<ProjectMembership>()
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .Join(
                _context.BusinessUsers,
                m => m.UserId,
                u => u.Id,
                (m, u) => new ProjectMemberDto
                {
                    UserId = u.Id,
                    DisplayName = u.DisplayName,
                    Email = u.Email.Value,
                    Role = u.Role,
                    AddedAt = m.AddedAt
                });
    }

    // ══════════════════════════════════════════════════════════════
    // GetReviewerCandidatesAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<ReviewerCandidateDto>> GetReviewerCandidatesAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await BuildReviewerCandidatesQuery(projectId).ToListAsync(ct);
    }

    /// <summary>
    /// Builds the reviewer-candidates projection: active TechnicalReviewer users
    /// who are members of the project, ordered by display name.
    /// </summary>
    private IQueryable<ReviewerCandidateDto> BuildReviewerCandidatesQuery(Guid projectId)
    {
        var eligibleReviewers = ApplyReviewerEligibilityFilter(
            _context.BusinessUsers.AsNoTracking());
        var projectMembers = ApplyProjectMembershipFilter(eligibleReviewers, projectId);

        return projectMembers
            .OrderBy(u => u.DisplayName)
            .Select(u => new ReviewerCandidateDto
            {
                UserId = u.Id,
                DisplayName = u.DisplayName,
                Email = u.Email.Value
            });
    }

    /// <summary>
    /// Scopes the user query to users who can be assigned as reviewers: active
    /// TechnicalReviewers.
    /// </summary>
    private static IQueryable<User> ApplyReviewerEligibilityFilter(IQueryable<User> query)
    {
        return query.Where(u =>
            u.Role == UserRole.TechnicalReviewer
            && u.Status == UserStatus.Active);
    }

    /// <summary>
    /// Scopes a user query to users who are members of the given project. Uses a
    /// subquery over <see cref="ProjectMembership"/> because <see cref="User"/> has
    /// no navigation to its memberships (cross-aggregate reference by ID only).
    /// </summary>
    private IQueryable<User> ApplyProjectMembershipFilter(
        IQueryable<User> query, Guid projectId)
    {
        return query.Where(u => _context.Set<ProjectMembership>()
            .Any(m => m.ProjectId == projectId && m.UserId == u.Id));
    }

    // ══════════════════════════════════════════════════════════════
    // IsMemberAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<bool> IsMemberAsync(
        Guid projectId, Guid userId, CancellationToken ct = default)
    {
        return await BuildMembershipQuery(projectId, userId).AnyAsync(ct);
    }

    /// <summary>
    /// Builds the membership-existence query. Used by <c>IsMemberAsync</c> and
    /// (via re-composition) by any future project-membership existence checks.
    /// </summary>
    private IQueryable<ProjectMembership> BuildMembershipQuery(
        Guid projectId, Guid userId)
    {
        return _context.Set<ProjectMembership>()
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.UserId == userId);
    }
}