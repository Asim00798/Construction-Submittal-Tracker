using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.Details.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Submittals.Controllers;

/// <summary>Read-only actions — any authenticated user who is a project member.</summary>
public sealed class SubmittalsDetailsController : Controller
{
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICompanyQueryService _companyRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalsDetailsController(
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ISpecSectionQueryService specSectionRead,
        ICompanyQueryService companyRead,
        IUserQueryService userRead,
        ICurrentUserService currentUser)
    {
        _read = read;
        _projectRead = projectRead;
        _specSectionRead = specSectionRead;
        _companyRead = companyRead;
        _userRead = userRead;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        // Admin gets read-only submittal access across all projects. Membership is
        // bypassed for Admin on this read path only; DownloadDocument below shares
        // the same bypass. Write paths still gate via Application (CROSS-010).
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

    // ── Shared helpers ──────────────────────────────────────────────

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
        SubmittalStatus.Draft => "Draft",
        SubmittalStatus.Submitted => "Submitted",
        SubmittalStatus.UnderReview => "Under Review",
        SubmittalStatus.Approved => "Approved",
        SubmittalStatus.AwaitingAcknowledgement => "Awaiting Acknowledgement",
        SubmittalStatus.Closed => "Closed",
        SubmittalStatus.RevisionRequired => "Revision Required",
        SubmittalStatus.Rejected => "Rejected",
        SubmittalStatus.Withdrawn => "Withdrawn",
        SubmittalStatus.Abandoned => "Abandoned",
        _ => status.ToString()
    };
}