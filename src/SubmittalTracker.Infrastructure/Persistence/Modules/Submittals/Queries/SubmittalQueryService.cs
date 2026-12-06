using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Queries;

public sealed class SubmittalQueryService : ISubmittalQueryService
{
    // Terminal statuses — a submittal in any of these no longer blocks archival.
    private static readonly SubmittalStatus[] TerminalStatuses =
    {
        SubmittalStatus.Approved,
        SubmittalStatus.Closed,
        SubmittalStatus.Rejected,
        SubmittalStatus.Withdrawn,
        SubmittalStatus.Abandoned,
    };

    private readonly SubmittalTrackerDbContext _context;

    public SubmittalQueryService(SubmittalTrackerDbContext context) => _context = context;

    public async Task<PagedResult<SubmittalListItemDto>> ListAsync(
    SubmittalListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.Submittals.AsNoTracking().AsQueryable();

        if (filter.ProjectId.HasValue)
            query = query.Where(s => s.ProjectId == filter.ProjectId.Value);
        if (filter.SpecSectionId.HasValue)
            query = query.Where(s => s.SpecSectionId == filter.SpecSectionId.Value);
        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);
        if (filter.ResponsibleCompanyId.HasValue)
            query = query.Where(s => s.ResponsibleCompanyId == filter.ResponsibleCompanyId.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = query.Where(s => s.Title.Contains(filter.SearchTerm));

        if (filter.MemberUserId.HasValue)
        {
            var memberUserId = filter.MemberUserId.Value;
            query = query.Where(s => _context.Set<Domain.Projects.Entities.ProjectMembership>()
                .Any(m => m.UserId == memberUserId && m.ProjectId == s.ProjectId));
        }

        if (filter.ReviewerUserId.HasValue)
        {
            var reviewerId = filter.ReviewerUserId.Value;
            query = query
                .Where(s => s.CurrentRevisionId != null)
                .Where(s => s.Revisions.Any(r =>
                    r.Id == s.CurrentRevisionId!.Value
                    && r.Review != null
                    && r.Review.ReviewerUserId == reviewerId));
        }

        if (filter.NonTerminalOnly == true)
            query = query.Where(s => !TerminalStatuses.Contains(s.Status));

        if (filter.Overdue == true)
        {
            var today = filter.Today ?? DateOnly.FromDateTime(DateTime.UtcNow);
            query = query
                .Where(s => s.Status == SubmittalStatus.Submitted
                    || s.Status == SubmittalStatus.UnderReview)
                .Where(s => s.CurrentRevisionId != null)
                .Where(s => s.Revisions.Any(r =>
                    r.Id == s.CurrentRevisionId!.Value
                    && r.ReturnByDate.HasValue
                    && r.ReturnByDate.Value < today));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SubmittalListItemDto
            {
                SubmittalId = s.Id,
                Number = s.Number.SpecSectionCode.Code + "-" + s.Number.Sequence.ToString("D3"),
                Title = s.Title,
                Status = s.Status,
                ProjectId = s.ProjectId,
                SpecSectionId = s.SpecSectionId,
                ResponsibleCompanyId = s.ResponsibleCompanyId,
                CreatedAt = s.CreatedAt,
                ClosedAt = s.ClosedAt
            })
            .ToListAsync(ct);

        return new PagedResult<SubmittalListItemDto>(items, page, pageSize, total);
    }

    public async Task<SubmittalDetailsDto?> GetByIdAsync(Guid submittalId, CancellationToken ct = default)
    {
        return await _context.Submittals
            .AsNoTracking()
            .Where(s => s.Id == submittalId)
            .Select(s => new SubmittalDetailsDto
            {
                SubmittalId = s.Id,
                Number = s.Number.SpecSectionCode.Code + "-" + s.Number.Sequence.ToString("D3"),
                Title = s.Title,
                Type = s.Type,
                Status = s.Status,
                ProjectId = s.ProjectId,
                SpecSectionId = s.SpecSectionId,
                ResponsibleCompanyId = s.ResponsibleCompanyId,
                CurrentRevisionId = s.CurrentRevisionId,
                CreatedAt = s.CreatedAt,
                ClosedAt = s.ClosedAt,
                Revisions = s.Revisions
                    .OrderBy(r => r.RevisionNumber)
                    .Select(r => new RevisionSummaryDto
                    {
                        RevisionId = r.Id,
                        RevisionNumber = r.RevisionNumber,
                        SubmittedAt = r.SubmittedAt,
                        SubmittedByUserId = r.SubmittedByUserId,
                        ReturnByDate = r.ReturnByDate,
                        PlannedReturnByDate = r.PlannedReturnByDate,
                        DocumentCount = r.Documents.Count,
                        // Documents exposed as (DocumentId, FileId, UploadedAt) tuples so the
                        // Details view can render Download links (DocumentId + FileId) and
                        // Remove forms (DocumentId) without a separate DTO type.
                        // Filename is not carried — reachable via IFileStorageService at
                        // download time, not needed for the list.
                        Documents = r.Documents
                            .OrderBy(d => d.CreatedAt)
                            .Select(d => new ValueTuple<Guid, Guid, DateTimeOffset>(
                                d.Id, d.File.FileId, d.CreatedAt))
                            .ToList(),
                        // Nullable-safe projections: draft/submitted revisions have no Review yet;
                        // unacknowledged revisions have no Acknowledgement. The `!` operator on
                        // navigation was removed because it does not survive SQL nullability.
                        ReviewerUserId = r.Review != null ? r.Review.ReviewerUserId : null,
                        Decision = r.Review != null ? r.Review.Decision : null,
                        Comments = r.Review != null ? r.Review.Comments : null,
                        DecidedAt = r.Review != null ? r.Review.DecidedAt : null,
                        AcknowledgedAt = r.Acknowledgement != null ? r.Acknowledgement.AcknowledgedAt : null
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<SubmittalAuditEntryDto>> GetAuditHistoryAsync(
        Guid submittalId, CancellationToken ct = default)
    {
        return await _context.Submittals
            .AsNoTracking()
            .Where(s => s.Id == submittalId)
            .SelectMany(s => s.StatusTransitions)
            .OrderBy(t => t.ChangedAt)
            .Select(t => new SubmittalAuditEntryDto
            {
                TransitionId = t.Id,
                FromStatus = t.FromStatus,
                ToStatus = t.ToStatus,
                ChangedByUserId = t.ChangedByUserId,
                ChangedAt = t.ChangedAt,
                Reason = t.Reason
            })
            .ToListAsync(ct);
    }

    public async Task<bool> HasNonTerminalSubmittalsAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await WhereNonTerminal(_context.Submittals.AsNoTracking())
            .AnyAsync(s => s.ProjectId == projectId, ct);
    }

    public async Task<bool> HasNonTerminalSubmittalsForCompanyAsync(
        Guid companyId, CancellationToken ct = default)
    {
        return await WhereNonTerminal(_context.Submittals.AsNoTracking())
            .AnyAsync(s => s.ResponsibleCompanyId == companyId, ct);
    }

    public async Task<bool> IsAssignedReviewerOnAnyUnderReviewSubmittalAsync(
        Guid userId, CancellationToken ct = default)
    {
        // CROSS-008 — only the CURRENT revision's reviewer counts. A reviewer whose
        // work completed on a prior revision of a submittal now UnderReview for
        // someone else is NOT "assigned"; their deactivation should be permitted.
        return await _context.Submittals
            .AsNoTracking()
            .Where(s => s.Status == SubmittalStatus.UnderReview)
            .Where(s => s.CurrentRevisionId != null)
            .Where(s => s.Revisions.Any(r =>
                r.Id == s.CurrentRevisionId!.Value
                && r.Review != null
                && r.Review.ReviewerUserId == userId))
            .AnyAsync(ct);
    }

    public async Task<bool> IsSpecSectionReferencedInProjectAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default)
    {
        return await _context.Submittals
            .AsNoTracking()
            .AnyAsync(s => s.ProjectId == projectId && s.SpecSectionId == specSectionId, ct);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private static IQueryable<Submittal> WhereNonTerminal(IQueryable<Submittal> query)
        => query.Where(s => !TerminalStatuses.Contains(s.Status));
}