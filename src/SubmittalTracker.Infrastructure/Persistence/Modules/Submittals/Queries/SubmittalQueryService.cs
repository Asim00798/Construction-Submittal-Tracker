using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Queries;

public sealed class SubmittalQueryService : ISubmittalQueryService
{
    /// <summary>
    /// Represents the set of domain enum <see cref="SubmittalStatus"/> 
    /// </summary>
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

    // ══════════════════════════════════════════════════════════════
    // ListAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<PagedResult<SubmittalListItemDto>> ListAsync(
        SubmittalListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(filter);
        var total = await query.CountAsync(ct);
        var items = await ProjectPageAsync(query, page, pageSize, ct);

        return new PagedResult<SubmittalListItemDto>(items, page, pageSize, total);
    }

    /// <summary>
    /// Composes the full filter chain for the submittal list. Every filter is
    /// applied via a named helper so the composition reads as a clean list of
    /// dimensions — scalar filters and structural filters are handled uniformly.
    /// </summary>
    private IQueryable<Submittal> BuildFilteredQuery(SubmittalListFilter filter)
    {
        var query = _context.Submittals.AsNoTracking();

        if (filter.ProjectId.HasValue)
            query = ApplyProjectFilter(query, filter.ProjectId.Value);
        if (filter.SpecSectionId.HasValue)
            query = ApplySpecSectionFilter(query, filter.SpecSectionId.Value);
        if (filter.Status.HasValue)
            query = ApplyStatusFilter(query, filter.Status.Value);
        if (filter.ResponsibleCompanyId.HasValue)
            query = ApplyResponsibleCompanyFilter(query, filter.ResponsibleCompanyId.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = ApplySearchFilter(query, filter.SearchTerm);

        if (filter.MemberUserId.HasValue)
            query = ApplyMembershipFilter(query, filter.MemberUserId.Value);
        if (filter.ReviewerUserId.HasValue)
            query = ApplyReviewerFilter(query, filter.ReviewerUserId.Value);
        if (filter.NonTerminalOnly == true)
            query = WhereNonTerminal(query);
        if (filter.Overdue == true)
            query = ApplyOverdueFilter(query, filter.Today ?? DateOnly.FromDateTime(DateTime.UtcNow));

        return query;
    }

    // ── Scalar filters ──────────────────────────────────────────────

    /// <summary>Scopes the query to a single project.</summary>
    private static IQueryable<Submittal> ApplyProjectFilter(
        IQueryable<Submittal> query, Guid projectId)
        => query.Where(s => s.ProjectId == projectId);

    /// <summary>Scopes the query to a single spec section.</summary>
    private static IQueryable<Submittal> ApplySpecSectionFilter(
        IQueryable<Submittal> query, Guid specSectionId)
        => query.Where(s => s.SpecSectionId == specSectionId);

    /// <summary>Scopes the query to a single status.</summary>
    private static IQueryable<Submittal> ApplyStatusFilter(
        IQueryable<Submittal> query, SubmittalStatus status)
        => query.Where(s => s.Status == status);

    /// <summary>Scopes the query to a single responsible company.</summary>
    private static IQueryable<Submittal> ApplyResponsibleCompanyFilter(
        IQueryable<Submittal> query, Guid companyId)
        => query.Where(s => s.ResponsibleCompanyId == companyId);

    /// <summary>Free-text search across submittal Title.</summary>
    private static IQueryable<Submittal> ApplySearchFilter(
        IQueryable<Submittal> query, string term)
        => query.Where(s => s.Title.Contains(term));

    // ── Structural filters ──────────────────────────────────────────

    /// <summary>
    /// Membership filter — scopes submittals to those in projects the user belongs to.
    /// </summary>
    private IQueryable<Submittal> ApplyMembershipFilter(IQueryable<Submittal> query, Guid userId)
    {
        return query.Where(s => _context.Set<Domain.Projects.Entities.ProjectMembership>()
            .Any(m => m.UserId == userId && m.ProjectId == s.ProjectId));
    }

    /// <summary>
    /// Reviewer filter — scopes submittals to those where the given user is the
    /// currently assigned reviewer on the current revision.
    /// </summary>
    private static IQueryable<Submittal> ApplyReviewerFilter(IQueryable<Submittal> query, Guid reviewerId)
    {
        return query
            .Where(s => s.CurrentRevisionId != null)
            .Where(s => s.Revisions.Any(r =>
                r.Id == s.CurrentRevisionId!.Value
                && r.Review != null
                && r.Review.ReviewerUserId == reviewerId));
    }

    /// <summary>
    /// Overdue filter — scopes to Submitted/UnderReview submittals whose current
    /// revision has a Return-By date in the past.
    /// </summary>
    private static IQueryable<Submittal> ApplyOverdueFilter(IQueryable<Submittal> query, DateOnly today)
    {
        return query
            .Where(s => s.Status == SubmittalStatus.Submitted
                || s.Status == SubmittalStatus.UnderReview)
            .Where(s => s.CurrentRevisionId != null)
            .Where(s => s.Revisions.Any(r =>
                r.Id == s.CurrentRevisionId!.Value
                && r.ReturnByDate.HasValue
                && r.ReturnByDate.Value < today));
    }

    /// <summary>
    /// Applies ordering, pagination, and the list-item projection to a filtered query.
    /// </summary>
    private static Task<List<SubmittalListItemDto>> ProjectPageAsync(
        IQueryable<Submittal> query, int page, int pageSize, CancellationToken ct)
    {
        return query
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
    }

    // ══════════════════════════════════════════════════════════════
    // GetByIdAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<SubmittalDetailsDto?> GetByIdAsync(Guid submittalId, CancellationToken ct = default)
    {
        return await BuildDetailsQuery(submittalId).FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Builds the details projection for a single submittal. The projection is
    /// composed of three extracted object-initializer methods (details → revision
    /// summary → document reference) so each level's shape is readable in isolation.
    /// </summary>
    private IQueryable<SubmittalDetailsDto> BuildDetailsQuery(Guid submittalId)
    {
        return _context.Submittals
            .AsNoTracking()
            .AsSplitQuery()
            .Where(s => s.Id == submittalId)
            .Select(s => ProjectDetails(s));
    }

    /// <summary>
    /// Outer projection: <see cref="Submittal"/> → <see cref="SubmittalDetailsDto"/>.
    /// </summary>
    private static SubmittalDetailsDto ProjectDetails(Submittal s) => new()
    {
        SubmittalId = s.Id,
        Number = s.Number.SpecSectionCode.Code + "-" + s.Number.Sequence.ToString("D3"),
        Title = s.Title,
        Type = s.Type,
        Status = s.Status,
        ProjectId = s.ProjectId,
        SpecSectionId = s.SpecSectionId,
        ResponsibleCompanyId = s.ResponsibleCompanyId,

        // Effective current revision: the persisted FK is null for initial revisions
        // (Data Model EX-01). Project the fallback — highest-numbered revision — so any
        // consumer of this DTO gets a non-null value. Kept inline (not extracted) because
        // it is a correlated subquery — extraction would rely on EF Core's translator to
        // inline a method body that itself contains a subquery, which is not guaranteed.
        CurrentRevisionId = s.CurrentRevisionId
            ?? s.Revisions
                .OrderByDescending(r => r.RevisionNumber)
                .Select(r => (Guid?)r.Id)
                .FirstOrDefault(),

        CreatedAt = s.CreatedAt,
        ClosedAt = s.ClosedAt,
        Revisions = s.Revisions
            .OrderBy(r => r.RevisionNumber)
            .Select(r => ProjectRevisionSummary(r))
            .ToList()
    };

    /// <summary>
    /// Middle projection: <see cref="Revision"/> → <see cref="RevisionSummaryDto"/>.
    /// Projects the submission metadata, review outcome, and the revision's documents.
    /// </summary>
    private static RevisionSummaryDto ProjectRevisionSummary(Revision r) => new()
    {
        RevisionId = r.Id,
        RevisionNumber = r.RevisionNumber,
        SubmittedAt = r.SubmittedAt,
        SubmittedByUserId = r.SubmittedByUserId,
        ReturnByDate = r.ReturnByDate,
        PlannedReturnByDate = r.PlannedReturnByDate,
        DocumentCount = r.Documents.Count,
        Documents = r.Documents
            .Select(d => ProjectDocumentRef(d))
            .ToList(),
        ReviewerUserId = r.Review != null ? r.Review.ReviewerUserId : null,
        Decision = r.Review != null ? r.Review.Decision : null,
        Comments = r.Review != null ? r.Review.Comments : null,
        DecidedAt = r.Review != null ? r.Review.DecidedAt : null,
        AcknowledgedAt = r.Acknowledgement != null ? r.Acknowledgement.AcknowledgedAt : null
    };

    /// <summary>
    /// Inner projection: <see cref="SubmittalDocument"/> → <see cref="SubmittalDocumentRefDto"/>.
    /// Only the document identity and file ID — file metadata (name, size, content type)
    /// is loaded separately by the controller via <c>IFileStorageService.GetMetadataAsync</c>.
    /// </summary>
    private static SubmittalDocumentRefDto ProjectDocumentRef(SubmittalDocument d)
        => new(d.Id, d.File.FileId, d.CreatedAt);

    // ══════════════════════════════════════════════════════════════
    // GetAuditHistoryAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<SubmittalAuditEntryDto>> GetAuditHistoryAsync(
        Guid submittalId, CancellationToken ct = default)
    {
        return await BuildAuditHistoryQuery(submittalId).ToListAsync(ct);
    }

    /// <summary>
    /// Builds the audit-trail projection for a submittal — its status transitions
    /// ordered chronologically.
    /// </summary>
    private IQueryable<SubmittalAuditEntryDto> BuildAuditHistoryQuery(Guid submittalId)
    {
        return _context.Submittals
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
            });
    }

    // ══════════════════════════════════════════════════════════════
    // CROSS-rule checks
    // ══════════════════════════════════════════════════════════════

    public async Task<bool> HasNonTerminalSubmittalsAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await BuildNonTerminalProjectQuery(projectId).AnyAsync(ct);
    }

    /// <summary>CROSS-009 — non-terminal submittals in a project.</summary>
    private IQueryable<Submittal> BuildNonTerminalProjectQuery(Guid projectId)
    {
        return WhereNonTerminal(_context.Submittals.AsNoTracking())
            .Where(s => s.ProjectId == projectId);
    }

    public async Task<bool> HasNonTerminalSubmittalsForCompanyAsync(
        Guid companyId, CancellationToken ct = default)
    {
        return await BuildNonTerminalCompanyQuery(companyId).AnyAsync(ct);
    }

    /// <summary>CROSS-007 — non-terminal submittals referencing a company.</summary>
    private IQueryable<Submittal> BuildNonTerminalCompanyQuery(Guid companyId)
    {
        return WhereNonTerminal(_context.Submittals.AsNoTracking())
            .Where(s => s.ResponsibleCompanyId == companyId);
    }

    public async Task<bool> IsAssignedReviewerOnAnyUnderReviewSubmittalAsync(
        Guid userId, CancellationToken ct = default)
    {
        return await BuildAssignedReviewerQuery(userId).AnyAsync(ct);
    }

    /// <summary>
    /// CROSS-008 — only the CURRENT revision's reviewer counts. A reviewer whose
    /// work completed on a prior revision of a submittal now UnderReview for
    /// someone else is not "assigned."
    /// </summary>
    private IQueryable<Submittal> BuildAssignedReviewerQuery(Guid userId)
    {
        return _context.Submittals
            .AsNoTracking()
            .Where(s => s.Status == SubmittalStatus.UnderReview)
            .Where(s => s.CurrentRevisionId != null)
            .Where(s => s.Revisions.Any(r =>
                r.Id == s.CurrentRevisionId!.Value
                && r.Review != null
                && r.Review.ReviewerUserId == userId));
    }

    public async Task<bool> IsSpecSectionReferencedInProjectAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default)
    {
        return await BuildSpecSectionReferenceQuery(projectId, specSectionId).AnyAsync(ct);
    }

    /// <summary>CROSS-005 — any submittal referencing the spec section in the project.</summary>
    private IQueryable<Submittal> BuildSpecSectionReferenceQuery(Guid projectId, Guid specSectionId)
    {
        return _context.Submittals
            .AsNoTracking()
            .Where(s => s.ProjectId == projectId && s.SpecSectionId == specSectionId);
    }

    // ══════════════════════════════════════════════════════════════
    // Shared helpers
    // ══════════════════════════════════════════════════════════════

    private static IQueryable<Submittal> WhereNonTerminal(IQueryable<Submittal> query)
        => query.Where(s => !TerminalStatuses.Contains(s.Status));
}