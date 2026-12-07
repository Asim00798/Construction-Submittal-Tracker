using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.ViewModels.Details;
using SubmittalTracker.Web.Features.Submittals.ViewModels.List;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.Controllers;

/// <summary>Read-only actions — any authenticated user who is a project member.</summary>
public sealed class SubmittalsController : Controller
{
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICompanyQueryService _companyRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorage;

    public SubmittalsController(
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ISpecSectionQueryService specSectionRead,
        ICompanyQueryService companyRead,
        IUserQueryService userRead,
        ICurrentUserService currentUser,
        IFileStorageService fileStorage)
    {
        _read = read;
        _projectRead = projectRead;
        _specSectionRead = specSectionRead;
        _companyRead = companyRead;
        _userRead = userRead;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
    string? searchTerm, Guid? projectId, Guid? specSectionId, Guid? companyId,
    SubmittalStatus? statusFilter, bool? overdue, Guid? reviewerUserId, bool? nonTerminal,
    int page = 1, CancellationToken ct = default)
    {
        var filter = new SubmittalListFilter
        {
            SearchTerm = searchTerm,
            ProjectId = projectId,
            SpecSectionId = specSectionId,
            ResponsibleCompanyId = companyId,
            Status = statusFilter,
            Overdue = overdue,
            ReviewerUserId = reviewerUserId,
            NonTerminalOnly = nonTerminal,
            // Non-admin sees only submittals in their projects — consistent with the
            // dashboard counts and the Details page's 404 for non-members.
            MemberUserId = _currentUser.Role == UserRole.SystemAdministrator
                ? null
                : _currentUser.UserId!.Value
        };

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        var projectNames = await LoadProjectNamesAsync(result.Items, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = new List<SubmittalListItemViewModel>(result.Items.Count);
        foreach (var s in result.Items)
        {
            var dto = await _read.GetByIdAsync(s.SubmittalId, ct);
            var currentRev = dto?.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
            var returnBy = currentRev?.ReturnByDate;
            var isOverdue = returnBy.HasValue
                && returnBy.Value < today
                && (s.Status == SubmittalStatus.Submitted || s.Status == SubmittalStatus.UnderReview);

            items.Add(SubmittalListItemViewModel.From(
                s,
                projectNames.GetValueOrDefault(s.ProjectId) ?? "(unknown project)",
                returnBy,
                isOverdue));
        }

        return View(new SubmittalListViewModel
        {
            SearchTerm = searchTerm,
            ProjectIdFilter = projectId,
            SpecSectionIdFilter = specSectionId,
            CompanyIdFilter = companyId,
            StatusFilter = statusFilter,
            OverdueOnly = overdue,
            Items = items,
            Pager = new PagerInfo { Page = result.Page, PageSize = result.PageSize, TotalCount = result.TotalCount },
            Projects = await BuildProjectOptionsAsync(ct),
            Companies = await BuildCompanyOptionsAsync(ct),
            SpecSections = await BuildSpecSectionOptionsAsync(ct)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        // Admin gets read-only submittal access across all projects. Membership is
        // bypassed for Admin only on this read path; DownloadDocument, write paths,
        // and every other role-specific operation still require membership / role.
        if (_currentUser.Role != UserRole.SystemAdministrator
            && !await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
        {
            return NotFound();
        }

        var project = await _projectRead.GetByIdAsync(dto.ProjectId, ct);
        var specSection = await _specSectionRead.GetByIdAsync(dto.SpecSectionId, ct);
        var company = await _companyRead.GetByIdAsync(dto.ResponsibleCompanyId, ct);
        var audit = await _read.GetAuditHistoryAsync(id, ct);

        var userIds = new HashSet<Guid>();
        foreach (var rev in dto.Revisions)
        {
            if (rev.SubmittedByUserId.HasValue) userIds.Add(rev.SubmittedByUserId.Value);
            if (rev.ReviewerUserId.HasValue) userIds.Add(rev.ReviewerUserId.Value);
        }
        var userNames = await LoadUserNamesAsync(userIds, ct);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var revisions = dto.Revisions
            .OrderByDescending(r => r.RevisionNumber)
            .Select(r => MapRevision(r, dto.CurrentRevisionId, userNames, today))
            .ToList();

        var currentRev = revisions.FirstOrDefault(r => r.IsCurrent);
        var currentRevisionDto = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        var docCount = currentRev?.Documents.Count ?? 0;

        var role = _currentUser.Role;
        var userId = _currentUser.UserId;
        var status = dto.Status;
        var isSubmitter = role == UserRole.Submitter;
        var isPm = role == UserRole.ProjectManager;
        var isReviewer = role == UserRole.TechnicalReviewer;

        var isAssignedReviewer =
            status == SubmittalStatus.UnderReview
            && currentRevisionDto?.ReviewerUserId.HasValue == true
            && currentRevisionDto.ReviewerUserId.Value == userId;

        var actions = new SubmittalActionFlags
        {
            CanAddDocument = status == SubmittalStatus.Draft && isSubmitter,
            CanRemoveDocument = status == SubmittalStatus.Draft && isSubmitter,
            CanSubmitInitial = status == SubmittalStatus.Draft && isSubmitter && docCount > 0,
            CanWithdraw = status == SubmittalStatus.Draft && isSubmitter,
            CanSetPlannedReturnByDate = status == SubmittalStatus.Draft && isPm,
            CanOverrideReturnByDate =
                (status == SubmittalStatus.Submitted || status == SubmittalStatus.UnderReview) && isPm,
            CanAssignReviewer = status == SubmittalStatus.Submitted && isPm,
            CanReassignReviewer = status == SubmittalStatus.UnderReview && isPm,
            CanRecordDecision = status == SubmittalStatus.UnderReview && isReviewer && isAssignedReviewer,
            CanAcknowledge = status == SubmittalStatus.AwaitingAcknowledgement && isSubmitter,
            CanSubmitNewRevision = status == SubmittalStatus.RevisionRequired && isSubmitter,
            CanAbandon = status == SubmittalStatus.RevisionRequired && isSubmitter
        };

        return View(new SubmittalDetailsViewModel
        {
            SubmittalId = dto.SubmittalId,
            Number = dto.Number,
            Title = dto.Title,
            TypeLabel = FormatType(dto.Type),
            StatusBadge = StatusBadgeViewModel.From(dto.Status),
            CreatedAt = dto.CreatedAt,
            ClosedAt = dto.ClosedAt,
            ProjectName = project?.Name ?? "(unknown project)",
            SpecSectionDisplay = specSection is null
                ? "(unknown spec section)"
                : $"{specSection.Code} - {specSection.Title}",
            CompanyName = company?.Name ?? "(unknown company)",
            ProjectId = dto.ProjectId,
            CurrentRevisionId = dto.CurrentRevisionId ?? Guid.Empty,
            Revisions = revisions,
            AuditTrail = audit.Select(MapAudit).ToList(),
            Actions = actions,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Current(dto.Number)
            }
        });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(Guid id, Guid documentId, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        var doc = dto.Revisions.SelectMany(r => r.Documents)
            .FirstOrDefault(d => d.DocumentId == documentId);
        if (doc == default) return NotFound();

        var meta = await _fileStorage.GetMetadataAsync(doc.FileId, ct);
        var stream = await _fileStorage.OpenReadAsync(doc.FileId, ct);
        return File(stream, meta.ContentType, meta.FileName);
    }

    // ── Shared helpers (kept here since all view models reference them from this controller's views) ───

    private async Task<Dictionary<Guid, string>> LoadProjectNamesAsync(
        IReadOnlyList<SubmittalListItemDto> items, CancellationToken ct)
    {
        var map = new Dictionary<Guid, string>();
        foreach (var pid in items.Select(i => i.ProjectId).Distinct())
        {
            var p = await _projectRead.GetByIdAsync(pid, ct);
            if (p is not null) map[pid] = p.Name;
        }
        return map;
    }

    private async Task<Dictionary<Guid, string>> LoadUserNamesAsync(HashSet<Guid> userIds, CancellationToken ct)
    {
        var map = new Dictionary<Guid, string>();
        foreach (var id in userIds)
        {
            var u = await _userRead.GetByIdAsync(id, ct);
            if (u is not null) map[id] = u.DisplayName;
        }
        return map;
    }

    private async Task<IReadOnlyList<FilterOption>> BuildProjectOptionsAsync(CancellationToken ct)
    {
        var projects = await _projectRead.ListAsync(
            new ProjectListFilter { MemberUserId = _currentUser.UserId!.Value },
            page: 1, pageSize: 500, ct);
        var options = new List<FilterOption> { new(null, "All projects") };
        options.AddRange(projects.Items.Select(p => new FilterOption(p.ProjectId, p.Name)));
        return options;
    }

    private async Task<IReadOnlyList<FilterOption>> BuildCompanyOptionsAsync(CancellationToken ct)
    {
        var companies = await _companyRead.GetActiveAsync(ct);
        var options = new List<FilterOption> { new(null, "All companies") };
        options.AddRange(companies.Select(c => new FilterOption(c.CompanyId, c.Name)));
        return options;
    }

    private async Task<IReadOnlyList<FilterOption>> BuildSpecSectionOptionsAsync(CancellationToken ct)
    {
        var sections = await _specSectionRead.GetActiveAsync(ct);
        var options = new List<FilterOption> { new(null, "All spec sections") };
        options.AddRange(sections.Select(s => new FilterOption(s.SpecSectionId, $"{s.Code} - {s.Title}")));
        return options;
    }

    private static SubmittalRevisionItemViewModel MapRevision(
        RevisionSummaryDto r, Guid? currentRevisionId,
        Dictionary<Guid, string> userNames, DateOnly today)
    {
        var isOverdue = r.ReturnByDate.HasValue && r.ReturnByDate.Value < today && r.Decision is null;

        return new SubmittalRevisionItemViewModel
        {
            RevisionId = r.RevisionId,
            RevisionNumber = r.RevisionNumber,
            IsCurrent = r.RevisionId == currentRevisionId,
            SubmittedAt = r.SubmittedAt,
            SubmittedByName = r.SubmittedByUserId.HasValue
                ? userNames.GetValueOrDefault(r.SubmittedByUserId.Value) : null,
            ReturnByDate = r.ReturnByDate,
            PlannedReturnByDate = r.PlannedReturnByDate,
            IsOverdue = isOverdue,
            ReviewerName = r.ReviewerUserId.HasValue
                ? userNames.GetValueOrDefault(r.ReviewerUserId.Value) : null,
            Decision = r.Decision,
            DecisionBadge = StatusBadgeViewModel.From(r.Decision),
            Comments = r.Comments,
            DecidedAt = r.DecidedAt,
            AcknowledgedAt = r.AcknowledgedAt,
            Documents = r.Documents
        };
    }

    private static SubmittalAuditItemViewModel MapAudit(SubmittalAuditEntryDto a) => new()
    {
        TransitionId = a.TransitionId,
        FromStatusLabel = FormatStatus(a.FromStatus),
        ToStatusLabel = FormatStatus(a.ToStatus),
        ChangedAt = a.ChangedAt,
        Reason = a.Reason
    };

    internal static string FormatType(SubmittalType type) => type switch
    {
        SubmittalType.ShopDrawing => "Shop Drawing",
        SubmittalType.ProductData => "Product Data",
        SubmittalType.Sample => "Sample",
        SubmittalType.Mockup => "Mockup",
        SubmittalType.OAndM => "O&M Manual",
        SubmittalType.Warranty => "Warranty",
        SubmittalType.Certification => "Certification",
        _ => type.ToString()
    };

    internal static string FormatStatus(SubmittalStatus status) => status switch
    {
        SubmittalStatus.UnderReview => "Under Review",
        SubmittalStatus.AwaitingAcknowledgement => "Awaiting Acknowledgement",
        SubmittalStatus.RevisionRequired => "Revision Required",
        _ => status.ToString()
    };
}