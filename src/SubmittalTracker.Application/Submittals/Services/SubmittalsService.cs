using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Submittals.Internal;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Submittals.ValueObjects;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

public sealed class SubmittalsService : ISubmittalsService
{
    private readonly ISubmittalRepository _repository;
    private readonly SubmittalNumberGenerator _numberGenerator;
    private readonly IProjectQueryService _projects;
    private readonly ISpecSectionQueryService _specSections;
    private readonly ICompanyQueryService _companies;
    private readonly IUserQueryService _users;
    private readonly IFileStorageService _fileStorage;
    private readonly IFileUploadValidator _fileUploadValidator;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<SubmittalsService> _logger;

    public SubmittalsService(
        ISubmittalRepository repository,
        SubmittalNumberGenerator numberGenerator,
        IProjectQueryService projects,
        ISpecSectionQueryService specSections,
        ICompanyQueryService companies,
        IUserQueryService users,
        IFileStorageService fileStorage,
        IFileUploadValidator fileUploadValidator,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser,
        ILogger<SubmittalsService> logger)
    {
        _repository = repository;
        _numberGenerator = numberGenerator;
        _projects = projects;
        _specSections = specSections;
        _companies = companies;
        _users = users;
        _fileStorage = fileStorage;
        _fileUploadValidator = fileUploadValidator;
        _uow = uow;
        _clock = clock;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Write — draft phase ─────────────────────────────────────────

    public async Task<CreateSubmittalResult> CreateSubmittalAsync(
        CreateSubmittalRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInRole(UserRole.Submitter);

        return await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var actorId = _currentUser.UserId!.Value;

            var project = await GetActiveProjectForSubmissionAsync(
                request.ProjectId, actorId, innerCt);

            EnsureSpecSectionIsSelectedForProject(project.SpecSectionIds, request.SpecSectionId);

            await EnsureCompanyIsActiveAsync(request.ResponsibleCompanyId, innerCt);

            var number = await GenerateSubmittalNumberAsync(
                request.ProjectId, request.SpecSectionId, innerCt);

            var submittal = Submittal.Create(
                request.ProjectId,
                request.SpecSectionId,
                request.ResponsibleCompanyId,
                request.Type,
                number,
                request.Title);

            _repository.Add(submittal);

            _logger.LogInformation(
                "Submittal {SubmittalId} ({Number}) created in project {ProjectId} by {ActorUserId}",
                submittal.Id, number, request.ProjectId, actorId);

            return new CreateSubmittalResult
            {
                SubmittalId = submittal.Id,
                Number = number.ToString()
            };
        }, ct);
    }

    public async Task<Guid> AddDraftDocumentAsync(
    Guid submittalId, Stream content, string fileName, string contentType, string? description,
    CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        EnsureInRole(UserRole.Submitter);

        // A2 — validate before opening the transaction and before touching storage.
        await _fileUploadValidator.ValidateAsync(content, fileName, contentType, ct: ct);

        return await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            // Pre-check state before writing the file so a doomed request
            // does not leave an orphan on disk.
            if (submittal.Status != SubmittalStatus.Draft)
                throw new InvalidStateTransitionException(
                    $"Cannot add documents while the submittal is in status {submittal.Status}.");

            // File Storage Design PF-01 — file bytes first, then the DB row.
            var fileId = await _fileStorage.SaveAsync(
                content, fileName, contentType, description, innerCt);

            submittal.AddDocument(FileReference.Create(fileId));

            _logger.LogInformation(
                "Document {FileId} added to submittal {SubmittalId} by {ActorUserId}",
                fileId, submittalId, actorId);
            return fileId;
        }, ct);
    }

    public async Task RemoveDraftDocumentAsync(
    Guid submittalId, Guid documentId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.RemoveDocument(documentId);

            _logger.LogInformation(
                "Document {DocumentId} removed from submittal {SubmittalId} by {ActorUserId}",
                documentId, submittalId, actorId);
            return true;
        }, ct);
    }

    // ── Write — submission ──────────────────────────────────────────

    public async Task<SubmitRevisionResult> SubmitInitialRevisionAsync(
    Guid submittalId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        return await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var project = await LoadProjectAsync(submittal.ProjectId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.SubmitRevision(
                actorId,
                _clock.UtcNow,
                project.DefaultReviewPeriodDays,
                documents: null);

            _logger.LogInformation(
                "Submittal {SubmittalId} initial revision submitted by {ActorUserId}",
                submittalId, actorId);

            return ToSubmitRevisionResult(submittal);
        }, ct);
    }

    public async Task<SubmitRevisionResult> SubmitNewRevisionAsync(
    Guid submittalId, IReadOnlyList<DocumentUpload> documents, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(documents);
        EnsureInRole(UserRole.Submitter);

        EnsureDocumentListIsNotEmpty(documents);
        await ValidateAllUploadsAsync(documents, ct);

        return await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var project = await LoadProjectAsync(submittal.ProjectId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            // Pre-check state before writing files so a doomed request
            // does not leave N orphans on disk.
            if (submittal.Status != SubmittalStatus.RevisionRequired)
                throw new InvalidStateTransitionException(
                    $"Cannot submit a new revision while the submittal is in status {submittal.Status}.");

            var fileRefs = new List<FileReference>(documents.Count);
            foreach (var upload in documents)
            {
                var fileId = await _fileStorage.SaveAsync(
                    upload.Content, upload.FileName, upload.ContentType, upload.Description, innerCt);
                fileRefs.Add(FileReference.Create(fileId));
            }

            submittal.SubmitRevision(
                actorId, _clock.UtcNow, project.DefaultReviewPeriodDays, fileRefs);

            _logger.LogInformation(
                "Submittal {SubmittalId} revision {RevisionNumber} submitted by {ActorUserId}",
                submittalId, submittal.CurrentRevision.RevisionNumber, actorId);

            return ToSubmitRevisionResult(submittal);
        }, ct);
    }

    // ── Write — review workflow ─────────────────────────────────────

    public async Task AssignReviewerAsync(
        Guid submittalId, Guid reviewerUserId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            await ValidateTechnicalReviewerAsync(reviewerUserId, submittal.ProjectId, innerCt);

            submittal.AssignReviewer(reviewerUserId, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Reviewer {ReviewerUserId} assigned to submittal {SubmittalId} by {ActorUserId}",
                reviewerUserId, submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task ReassignReviewerAsync(
        Guid submittalId, Guid newReviewerUserId, string? reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            await ValidateTechnicalReviewerAsync(newReviewerUserId, submittal.ProjectId, innerCt);

            submittal.ReassignReviewer(newReviewerUserId, actorId, _clock.UtcNow, reason);

            _logger.LogInformation(
                "Reviewer reassigned to {NewReviewerUserId} on submittal {SubmittalId} by {ActorUserId}",
                newReviewerUserId, submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task RecordDecisionAsync(
    Guid submittalId, ReviewDecision decision, string? comments, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.TechnicalReviewer);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010 — project membership
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            // A4 — 403 only when the caller is provably not authorized for the current
            // review cycle. Wrong-state is left to the domain (400), preserving the
            // distinction between "not allowed" and "not valid right now."
            if (IsUnauthorizedReviewerAttempt(submittal, actorId))
            {
                throw new AuthorizationException(
                    "Only the reviewer assigned to this revision can record a decision.");
            }

            submittal.RecordDecision(actorId, decision, comments, _clock.UtcNow);

            _logger.LogInformation(
                "Decision {Decision} recorded on submittal {SubmittalId} by reviewer {ActorUserId}",
                decision, submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task AcknowledgeAsync(
    Guid submittalId, string? comments, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.Acknowledge(actorId, comments, _clock.UtcNow);

            _logger.LogInformation(
                "Submittal {SubmittalId} acknowledged by {ActorUserId}",
                submittalId, actorId);
            return true;
        }, ct);
    }

    // ── Write — Return-By management ────────────────────────────────

    public async Task SetPlannedReturnByDateAsync(
        Guid submittalId, DateOnly plannedDate, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.SetPlannedReturnByDate(plannedDate);

            _logger.LogInformation(
                "Planned Return-By date set on submittal {SubmittalId} by {ActorUserId}",
                submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task OverrideReturnByDateAsync(
        Guid submittalId, DateOnly newDate, string? reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.OverrideReturnByDate(newDate, reason, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Return-By date overridden on submittal {SubmittalId} by {ActorUserId}",
                submittalId, actorId);
            return true;
        }, ct);
    }

    // ── Write — voluntary termination ───────────────────────────────

    public async Task WithdrawAsync(Guid submittalId, string reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.Withdraw(reason, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Submittal {SubmittalId} withdrawn by {ActorUserId}", submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task AbandonAsync(Guid submittalId, string reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.Abandon(reason, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Submittal {SubmittalId} abandoned by {ActorUserId}", submittalId, actorId);
            return true;
        }, ct);
    }

    // ── Loaders ─────────────────────────────────────────────────────

    private async Task<Submittal> LoadSubmittalAsync(Guid submittalId, CancellationToken ct)
        => await _repository.GetByIdAsync(submittalId, ct)
            ?? throw new NotFoundException(nameof(Submittal), submittalId);

    private async Task<ProjectDetailsDto> LoadProjectAsync(Guid projectId, CancellationToken ct)
        => await _projects.GetByIdAsync(projectId, ct)
            ?? throw new NotFoundException(nameof(Domain.Projects.Entities.Project), projectId);

    // ── Create-authorization helpers ────────────────────────────────

    /// <summary>
    /// Loads the project for a create-submittal operation and verifies the caller
    /// is authorized. CROSS-010 membership is checked <em>before</em> project state,
    /// so non-members cannot probe status by observing error differences.
    /// </summary>
    private async Task<ProjectDetailsDto> GetActiveProjectForSubmissionAsync(
        Guid projectId, Guid actorId, CancellationToken ct)
    {
        var project = await LoadProjectAsync(projectId, ct);

        if (!await _projects.IsMemberAsync(projectId, actorId, ct))
            throw new AuthorizationException(
                "You must be a member of the project to create a submittal.");

        if (project.Status != ProjectStatus.Active)
            throw new InvariantViolationException(
                "Cannot create a submittal in an archived project.");

        return project;
    }

    private static void EnsureSpecSectionIsSelectedForProject(
        IReadOnlyList<Guid> projectSpecSectionIds, Guid specSectionId)
    {
        if (!projectSpecSectionIds.Contains(specSectionId))
            throw new InvariantViolationException(
                "Spec section is not selected for this project.");
    }

    private async Task EnsureCompanyIsActiveAsync(Guid companyId, CancellationToken ct)
    {
        var company = await _companies.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException(
                nameof(Domain.Companies.Entities.ResponsibleCompany), companyId);

        if (company.Status != CompanyStatus.Active)
            throw new InvariantViolationException("Cannot reference an archived company.");
    }

    private async Task<SubmittalNumber> GenerateSubmittalNumberAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct)
    {
        var spec = await _specSections.GetByIdAsync(specSectionId, ct)
            ?? throw new NotFoundException(nameof(SpecSection), specSectionId);

        var specCode = SpecSectionCode.Create(spec.Code);
        return await _numberGenerator.GenerateAsync(projectId, specCode, ct);
    }

    // ── Upload helpers ──────────────────────────────────────────────

    private static void EnsureDocumentListIsNotEmpty(IReadOnlyList<DocumentUpload> documents)
    {
        if (documents.Count == 0)
            throw new InvariantViolationException(
                "At least one document is required to submit a new revision.");
    }

    private async Task ValidateAllUploadsAsync(
        IReadOnlyList<DocumentUpload> documents, CancellationToken ct)
    {
        foreach (var upload in documents)
        {
            await _fileUploadValidator.ValidateAsync(
                upload.Content, upload.FileName, upload.ContentType,upload.Length, ct);
        }
    }

    // ── Submit-result helpers ───────────────────────────────────────

    private static SubmitRevisionResult ToSubmitRevisionResult(Submittal submittal)
    {
        var currentRevision = submittal.CurrentRevision;
        return new SubmitRevisionResult
        {
            SubmittalId = submittal.Id,
            RevisionId = currentRevision.Id,
            RevisionNumber = currentRevision.RevisionNumber,
            ReturnByDate = currentRevision.ReturnByDate!.Value
        };
    }

    // ── Reviewer helpers ────────────────────────────────────────────

    /// <summary>
    /// Validates a candidate reviewer for assignment/reassignment: exists, has the
    /// TechnicalReviewer role, is Active, and is a member of the project.
    /// </summary>
    private async Task ValidateTechnicalReviewerAsync(
        Guid reviewerUserId, Guid projectId, CancellationToken ct)
    {
        var reviewer = await _users.GetByIdAsync(reviewerUserId, ct)
            ?? throw new NotFoundException(nameof(Domain.Users.Entities.User), reviewerUserId);

        if (reviewer.Role != UserRole.TechnicalReviewer)
            throw new InvariantViolationException(
                "The selected user must have the TechnicalReviewer role.");

        if (reviewer.Status != UserStatus.Active)
            throw new InvariantViolationException(
                "Cannot assign a deactivated reviewer.");

        if (!await _projects.IsMemberAsync(projectId, reviewerUserId, ct))
            throw new InvariantViolationException(
                "The reviewer must be a member of the submittal's project.");
    }

    /// <summary>
    /// True when the submittal is in a state where a decision could legally be recorded,
    /// but the caller is not the assigned reviewer for that cycle. In that case the caller
    /// gets 403 (authorization). Any other state is left to the domain, which throws
    /// <c>InvalidStateTransitionException</c> (400).
    /// </summary>
    private static bool IsUnauthorizedReviewerAttempt(Submittal submittal, Guid actorId) =>
        submittal.Status == SubmittalStatus.UnderReview
        && submittal.CurrentRevision.Review?.ReviewerUserId != actorId;

    // ── Authorization helpers ───────────────────────────────────────

    private void EnsureInRole(UserRole required)
    {
        var role = _currentUser.Role;
        if (role != required)
            throw new AuthorizationException(
                $"Operation requires role '{required}'; current role is '{role?.ToString() ?? "none"}'.");
    }

    /// <summary>
    /// CROSS-010 — verifies the caller is a member of the project.
    /// Returns the caller's user id so callers can use it for audit logging.
    /// Throws <see cref="AuthorizationException"/> (HTTP 403) if not.
    /// </summary>
    private async Task<Guid> EnsureCallerIsProjectMemberAsync(
        Guid projectId, CancellationToken ct)
    {
        var actorId = _currentUser.UserId!.Value;
        if (!await _projects.IsMemberAsync(projectId, actorId, ct))
            throw new AuthorizationException(
                "You must be a member of the project to perform this operation.");
        return actorId;
    }
}