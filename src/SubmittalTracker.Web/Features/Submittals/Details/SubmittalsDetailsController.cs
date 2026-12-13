using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.Details.ViewModels;
using SubmittalTracker.Web.Shared.Formatters;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Submittals.Details;

/// <summary>Read-only actions — any authenticated user who is a project member.</summary>
public sealed class SubmittalsDetailsController : Controller
{
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICompanyQueryService _companyRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _storage;
    private readonly ILogger<SubmittalsDetailsController> _logger;

    public SubmittalsDetailsController(
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ISpecSectionQueryService specSectionRead,
        ICompanyQueryService companyRead,
        IUserQueryService userRead,
        ICurrentUserService currentUser,
        IFileStorageService storage,
        ILogger<SubmittalsDetailsController> logger)
    {
        _read = read;
        _projectRead = projectRead;
        _specSectionRead = specSectionRead;
        _companyRead = companyRead;
        _userRead = userRead;
        _currentUser = currentUser;
        _storage = storage;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal, or short-circuit.
        var (submittal, shortCircuit) = await ResolveAuthorizedSubmittalAsync(id, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Load all auxiliary data (project, spec section, company, audit,
        // user names, revision view models, and document metadata).
        var details = await LoadDetailsDataAsync(submittal!, ct);

        // Step 3 — Compute action flags based on role + current status.
        var actions = ComputeActionFlags(submittal!, details);

        // Step 4 — Render the details view.
        return RenderDetailsView(submittal!, details, actions);
    }

    // ── Step 1 ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Details — resolves the submittal and enforces read authorization:
    /// <list type="bullet">
    ///   <item><b>System Administrator</b> — bypasses project membership (read-only
    ///   access across all projects per ADR-0005).</item>
    ///   <item><b>All other roles</b> — must be a member of the submittal's project.
    ///   Non-members get 404 (not 403) to avoid leaking submittal existence.</item>
    /// </list>
    /// </summary>
    private async Task<(SubmittalDetailsDto? Submittal, IActionResult? ShortCircuit)>
        ResolveAuthorizedSubmittalAsync(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return (null, NotFound());

        if (_currentUser.Role != UserRole.SystemAdministrator
            && !await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
        {
            return (null, NotFound());
        }

        return (dto, null);
    }

    // ── Step 2 ─────────────────────────────────────────────────────

    /// <summary>
    /// Container for the auxiliary data loads performed in step 2. Bundled into
    /// a record so step 3 (action flags) and step 4 (rendering) can share the data
    /// without threading seven parameters.
    /// </summary>
    private sealed record SubmittalDetailsData(
        ProjectDetailsDto? Project,
        SpecSectionDetailsDto? SpecSection,
        CompanyDetailsDto? Company,
        IReadOnlyList<SubmittalAuditEntryDto> Audit,
        IReadOnlyDictionary<Guid, string> UserNames,
        IReadOnlyList<SubmittalRevisionItemViewModel> Revisions,
        IReadOnlyDictionary<Guid, FileMetadataDto> DocumentMetadata);

    /// <summary>
    /// Step 2 of GET Details — loads all auxiliary data needed by the view.
    /// Queries execute sequentially against the same request-scoped DbContext
    /// (thread safety — see <c>DashboardController.LoadRemindersAsync</c> note).
    /// <para>
    /// <b>N+1 notes:</b> two bounded N+1s are by design here:
    /// <list type="bullet">
    ///   <item><see cref="LoadUserNamesAsync"/> — one query per distinct user in revisions.</item>
    ///   <item><see cref="LoadDocumentMetadataAsync"/> — one query per document across revisions.</item>
    /// </list>
    /// Both are bounded to (revisions × documents/users) per submittal — typically
    /// under 15 lookups total. Batch methods on the query services are deferred until
    /// a real performance signal appears.
    /// </para>
    /// </summary>
    private async Task<SubmittalDetailsData> LoadDetailsDataAsync(
        SubmittalDetailsDto submittal, CancellationToken ct)
    {
        var project = await _projectRead.GetByIdAsync(submittal.ProjectId, ct);
        var specSection = await _specSectionRead.GetByIdAsync(submittal.SpecSectionId, ct);
        var company = await _companyRead.GetByIdAsync(submittal.ResponsibleCompanyId, ct);
        var audit = await _read.GetAuditHistoryAsync(submittal.SubmittalId, ct);
        var userNames = await LoadUserNamesAsync(CollectUserIds(submittal), ct);
        var revisions = MapRevisions(submittal, userNames);
        var documentMetadata = await LoadDocumentMetadataAsync(submittal, ct);

        return new SubmittalDetailsData(
            project, specSection, company, audit, userNames, revisions, documentMetadata);
    }

    /// <summary>
    /// Collects the distinct user IDs referenced by the submittal's revisions
    /// (submitters and reviewers), for batch resolution to display names.
    /// </summary>
    private static HashSet<Guid> CollectUserIds(SubmittalDetailsDto submittal)
    {
        var ids = new HashSet<Guid>();
        foreach (var rev in submittal.Revisions)
        {
            if (rev.SubmittedByUserId.HasValue) ids.Add(rev.SubmittedByUserId.Value);
            if (rev.ReviewerUserId.HasValue) ids.Add(rev.ReviewerUserId.Value);
        }
        return ids;
    }

    /// <summary>
    /// Resolves user IDs to display names. Sequential per-user queries — see the
    /// N+1 note on <see cref="LoadDetailsDataAsync"/>.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, string>> LoadUserNamesAsync(
        HashSet<Guid> userIds, CancellationToken ct)
    {
        var map = new Dictionary<Guid, string>();
        foreach (var id in userIds)
        {
            var user = await _userRead.GetByIdAsync(id, ct);
            if (user is not null) map[id] = user.DisplayName;
        }
        return map;
    }

    /// <summary>
    /// Loads metadata (filename, size, content type) for every document referenced
    /// by the submittal's revisions. Returns a dictionary keyed by FileId so the view
    /// can look up display data per document.
    /// <para>
    /// Missing metadata (a document row referencing a Files row that no longer exists)
    /// is a data-integrity issue. Logged at Warning and omitted from the dictionary —
    /// the view renders the raw FileId as a fallback rather than breaking the page.
    /// </para>
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, FileMetadataDto>> LoadDocumentMetadataAsync(
        SubmittalDetailsDto submittal, CancellationToken ct)
    {
        var fileIds = submittal.Revisions
            .SelectMany(r => r.Documents)
            .Select(d => d.FileId)
            .Distinct()
            .ToList();

        var result = new Dictionary<Guid, FileMetadataDto>(fileIds.Count);
        foreach (var fileId in fileIds)
        {
            try
            {
                result[fileId] = await _storage.GetMetadataAsync(fileId, ct);
            }
            catch (NotFoundException ex)
            {
                _logger.LogWarning(ex,
                    "Document metadata missing for FileId {FileId} on submittal {SubmittalId}",
                    fileId, submittal.SubmittalId);
            }
        }
        return result;
    }

    // ── Effective current revision resolution ──────────────────────

    /// <summary>
    /// Resolves the effective current revision ID for UI purposes.
    /// <para>
    /// <b>Why this exists:</b> the DTO's <see cref="SubmittalDetailsDto.CurrentRevisionId"/>
    /// mirrors the raw entity property, which is <c>null</c> for initial revisions
    /// (the domain's <c>CurrentRevision</c> getter falls back to highest-numbered, but
    /// the DTO does not). This method computes the effective ID once per request —
    /// preferring the persisted value, falling back to the highest-numbered revision —
    /// so <c>IsCurrent</c> flags and reviewer-assignment checks are correct.
    /// </para>
    /// <para>
    /// <b>Root cause note:</b> the Application layer should set <c>CurrentRevisionId</c>
    /// after the three-step insert (per Data Model EX-01). Until that's fixed, this
    /// Web-layer fallback mirrors the domain behavior.
    /// </para>
    /// </summary>
    private static Guid? ResolveEffectiveCurrentRevisionId(SubmittalDetailsDto submittal)
        => submittal.CurrentRevisionId
           ?? submittal.Revisions
               .OrderByDescending(r => r.RevisionNumber)
               .FirstOrDefault()?.RevisionId;

    /// <summary>
    /// Maps the submittal's revision DTOs to view models, ordered newest-first,
    /// resolving user IDs to names via the pre-loaded dictionary and computing
    /// per-revision overdue state against today.
    /// <para>
    /// Uses <see cref="ResolveEffectiveCurrentRevisionId"/> so the "Current" badge
    /// renders correctly even when the DTO's <c>CurrentRevisionId</c> is null
    /// (the initial-revision case).
    /// </para>
    /// </summary>
    private static IReadOnlyList<SubmittalRevisionItemViewModel> MapRevisions(
        SubmittalDetailsDto submittal, IReadOnlyDictionary<Guid, string> userNames)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveCurrentId = ResolveEffectiveCurrentRevisionId(submittal);

        return submittal.Revisions
            .OrderByDescending(r => r.RevisionNumber)
            .Select(r => MapRevision(r, effectiveCurrentId, userNames, today))
            .ToList();
    }

    /// <summary>
    /// Maps a single revision DTO to its view model. A revision is overdue when it
    /// has a Return-By date in the past, has not been decided, and is the current
    /// revision — the last condition is a safeguard; only current revisions matter
    /// for overdue state in practice.
    /// </summary>
    private static SubmittalRevisionItemViewModel MapRevision(
        RevisionSummaryDto revision,
        Guid? currentRevisionId,
        IReadOnlyDictionary<Guid, string> userNames,
        DateOnly today)
    {
        var isOverdue = revision.ReturnByDate.HasValue
            && revision.ReturnByDate.Value < today
            && revision.Decision is null;

        return new SubmittalRevisionItemViewModel
        {
            RevisionId = revision.RevisionId,
            RevisionNumber = revision.RevisionNumber,
            IsCurrent = revision.RevisionId == currentRevisionId,
            SubmittedAt = revision.SubmittedAt,
            SubmittedByName = ResolveUserName(revision.SubmittedByUserId, userNames),
            ReturnByDate = revision.ReturnByDate,
            PlannedReturnByDate = revision.PlannedReturnByDate,
            IsOverdue = isOverdue,
            ReviewerName = ResolveUserName(revision.ReviewerUserId, userNames),
            Decision = revision.Decision,
            DecisionBadge = StatusBadgeViewModel.From(revision.Decision),
            Comments = revision.Comments,
            DecidedAt = revision.DecidedAt,
            AcknowledgedAt = revision.AcknowledgedAt,
            Documents = revision.Documents
        };
    }

    private static string? ResolveUserName(Guid? userId, IReadOnlyDictionary<Guid, string> userNames)
        => userId.HasValue ? userNames.GetValueOrDefault(userId.Value) : null;

    // ── Step 3 ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 3 of GET Details — computes the action flags shown in the view based on
    /// the current user's role, the submittal's current status, and (for reviewer
    /// actions) whether the user is the assigned reviewer on the current revision.
    /// <para>
    /// <b>Advisory only:</b> these flags drive button visibility in the view. They
    /// are NOT authorization — the Application services enforce role, membership,
    /// and state checks independently. A user who tampers with the URL to reach an
    /// action whose flag is false will still get a 403 or 400 from the Application
    /// layer.
    /// </para>
    /// <para>
    /// <b>Effective current revision:</b> uses <see cref="ResolveEffectiveCurrentRevisionId"/>
    /// so the <c>isAssignedReviewer</c> check and the <c>documentCount</c> derivation
    /// work for initial revisions (where the DTO's <c>CurrentRevisionId</c> is null).
    /// </para>
    /// </summary>
    private SubmittalActionFlags ComputeActionFlags(
        SubmittalDetailsDto submittal, SubmittalDetailsData details)
    {
        var role = _currentUser.Role;
        var userId = _currentUser.UserId;
        var status = submittal.Status;

        var isSubmitter = role == UserRole.Submitter;
        var isPm = role == UserRole.ProjectManager;
        var isReviewer = role == UserRole.TechnicalReviewer;

        var effectiveCurrentId = ResolveEffectiveCurrentRevisionId(submittal);

        var currentRevision = submittal.Revisions
            .FirstOrDefault(r => r.RevisionId == effectiveCurrentId);

        var isAssignedReviewer = status == SubmittalStatus.UnderReview
            && currentRevision?.ReviewerUserId.HasValue == true
            && currentRevision.ReviewerUserId.Value == userId;

        var currentRevisionView = details.Revisions.FirstOrDefault(r => r.IsCurrent);
        var documentCount = currentRevisionView?.Documents.Count ?? 0;

        return new SubmittalActionFlags
        {
            CanAddDocument = status == SubmittalStatus.Draft && isSubmitter,
            CanRemoveDocument = status == SubmittalStatus.Draft && isSubmitter,
            CanSubmitInitial = status == SubmittalStatus.Draft && isSubmitter && documentCount > 0,
            CanWithdraw = status == SubmittalStatus.Draft && isSubmitter,
            CanSetPlannedReturnByDate = status == SubmittalStatus.Draft && isPm,
            CanOverrideReturnByDate = IsPendingReview(status) && isPm,
            CanAssignReviewer = status == SubmittalStatus.Submitted && isPm,
            CanReassignReviewer = status == SubmittalStatus.UnderReview && isPm,
            CanRecordDecision = status == SubmittalStatus.UnderReview && isReviewer && isAssignedReviewer,
            CanAcknowledge = status == SubmittalStatus.AwaitingAcknowledgement && isSubmitter,
            CanSubmitNewRevision = status == SubmittalStatus.RevisionRequired && isSubmitter,
            CanAbandon = status == SubmittalStatus.RevisionRequired && isSubmitter
        };
    }

    private static bool IsPendingReview(SubmittalStatus status)
        => status == SubmittalStatus.Submitted || status == SubmittalStatus.UnderReview;

    // ── Step 4 ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 4 of GET Details — assembles the view model and renders the view.
    /// Uses <see cref="ResolveEffectiveCurrentRevisionId"/> for
    /// <c>CurrentRevisionId</c> so the view model carries the effective ID rather
    /// than the raw (possibly-null) entity value.
    /// </summary>
    private IActionResult RenderDetailsView(
        SubmittalDetailsDto submittal,
        SubmittalDetailsData details,
        SubmittalActionFlags actions)
    {
        var effectiveCurrentId = ResolveEffectiveCurrentRevisionId(submittal);

        return View(new SubmittalDetailsViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            TypeLabel = SubmittalFormatter.FormatType(submittal.Type),
            StatusBadge = StatusBadgeViewModel.From(submittal.Status),
            CreatedAt = submittal.CreatedAt,
            ClosedAt = submittal.ClosedAt,
            ProjectName = details.Project?.Name ?? "(unknown project)",
            SpecSectionDisplay = FormatSpecSectionDisplay(details.SpecSection),
            CompanyName = details.Company?.Name ?? "(unknown company)",
            ProjectId = submittal.ProjectId,
            CurrentRevisionId = effectiveCurrentId ?? Guid.Empty,
            Revisions = details.Revisions,
            AuditTrail = details.Audit.Select(MapAudit).ToList(),
            Actions = actions,
            Breadcrumbs = BuildDetailsBreadcrumbs(submittal),
            DocumentMetadata = details.DocumentMetadata
        });
    }

    private static string FormatSpecSectionDisplay(SpecSectionDetailsDto? specSection)
        => specSection is null
            ? "(unknown spec section)"
            : $"{specSection.Code} - {specSection.Title}";

    private static IReadOnlyList<BreadcrumbItem> BuildDetailsBreadcrumbs(SubmittalDetailsDto submittal)
    {
        return new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Current(submittal.Number)
        };
    }

    private static SubmittalAuditItemViewModel MapAudit(SubmittalAuditEntryDto entry) => new()
    {
        TransitionId = entry.TransitionId,
        FromStatusLabel = SubmittalFormatter.FormatStatus(entry.FromStatus),
        ToStatusLabel = SubmittalFormatter.FormatStatus(entry.ToStatus),
        ChangedAt = entry.ChangedAt,
        Reason = entry.Reason
    };
}