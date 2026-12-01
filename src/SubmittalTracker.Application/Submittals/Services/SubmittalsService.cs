using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Submittals.Internal;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

public sealed class SubmittalsService : ISubmittalsService
{
    private readonly ISubmittalRepository _repository;
    private readonly ISubmittalQueryService _query;
    private readonly SubmittalNumberGenerator _numberGenerator;
    private readonly IProjectQueryService _projects;
    private readonly ISpecSectionQueryService _specSections;
    private readonly ICompanyQueryService _companies;
    private readonly IUserQueryService _users;
    private readonly IFileStorageService _fileStorage;
    private readonly IFileUploadValidator _fileUploadValidator;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<SubmittalsService> _logger;

    public SubmittalsService(
        ISubmittalRepository repository,
        ISubmittalQueryService query,
        SubmittalNumberGenerator numberGenerator,
        IProjectQueryService projects,
        ISpecSectionQueryService specSections,
        ICompanyQueryService companies,
        IUserQueryService users,
        IFileStorageService fileStorage,
        IFileUploadValidator fileUploadValidator,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        ILogger<SubmittalsService> logger)
    {
        _repository = repository;
        _query = query;
        _numberGenerator = numberGenerator;
        _projects = projects;
        _specSections = specSections;
        _companies = companies;
        _users = users;
        _fileStorage = fileStorage;
        _fileUploadValidator = fileUploadValidator;
        _uow = uow;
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
            var project = await _projects.GetByIdAsync(request.ProjectId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Projects.Entities.Project), request.ProjectId);

            if (project.Status != Domain.Projects.Enums.ProjectStatus.Active)
                throw new InvariantViolationException("Cannot create a submittal in an archived project.");

            if (!project.SpecSectionIds.Contains(request.SpecSectionId))
                throw new InvariantViolationException(
                    "Spec section is not selected for this project.");

            var company = await _companies.GetByIdAsync(request.ResponsibleCompanyId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Companies.Entities.ResponsibleCompany), request.ResponsibleCompanyId);

            if (company.Status != Domain.Companies.Enums.CompanyStatus.Active)
                throw new InvariantViolationException("Cannot reference an archived company.");

            var specDto = await _specSections.GetByIdAsync(request.SpecSectionId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.SpecSections.Entities.SpecSection), request.SpecSectionId);

            var specCode = SpecSectionCode.Create(specDto.Code);
            var number = await _numberGenerator.GenerateAsync(request.ProjectId, specCode, innerCt);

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
                submittal.Id, number, request.ProjectId, _currentUser.UserId);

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

        return await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            // Validate before opening the transaction and before touching storage.
            await _fileUploadValidator.ValidateAsync(content, fileName, contentType, ct: ct);

            // Save file bytes first (per File Storage Design PF-01)
            var fileId = await _fileStorage.SaveAsync(content, fileName, contentType, description, innerCt);

            var fileRef = FileReference.Create(fileId);
            submittal.AddDocument(fileRef);

            _logger.LogInformation(
                "Document {FileId} added to submittal {SubmittalId} by {ActorUserId}",
                fileId, submittalId, _currentUser.UserId);
            return fileId;
        }, ct);
    }

    public async Task RemoveDraftDocumentAsync(
        Guid submittalId, Guid documentId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            submittal.RemoveDocument(documentId);

            _logger.LogInformation(
                "Document {DocumentId} removed from submittal {SubmittalId} by {ActorUserId}",
                documentId, submittalId, _currentUser.UserId);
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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var project = await _projects.GetByIdAsync(submittal.ProjectId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Projects.Entities.Project), submittal.ProjectId);

            var actorId = _currentUser.UserId!.Value;
            submittal.SubmitRevision(
                actorId,
                DateTimeOffset.UtcNow,
                project.DefaultReviewPeriodDays,
                documents: null);

            var currentRevision = submittal.CurrentRevision;

            _logger.LogInformation(
                "Submittal {SubmittalId} initial revision submitted by {ActorUserId}",
                submittalId, actorId);

            return new SubmitRevisionResult
            {
                SubmittalId = submittal.Id,
                RevisionId = currentRevision.Id,
                RevisionNumber = currentRevision.RevisionNumber,
                ReturnByDate = currentRevision.ReturnByDate!.Value
            };
        }, ct);
    }

    public async Task<SubmitRevisionResult> SubmitNewRevisionAsync(
        Guid submittalId, IReadOnlyList<DocumentUpload> documents, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(documents);
        EnsureInRole(UserRole.Submitter);

        if (documents.Count == 0)
            throw new InvariantViolationException("At least one document is required to submit a new revision.");
        
        // Validate all uploads before opening the transaction.
        foreach (var upload in documents)
        {
            await _fileUploadValidator.ValidateAsync(
                upload.Content, upload.FileName, upload.ContentType, ct: ct);
        }

        return await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var project = await _projects.GetByIdAsync(submittal.ProjectId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Projects.Entities.Project), submittal.ProjectId);

            // Save each upload — build the FileReference list.
            var fileRefs = new List<FileReference>(documents.Count);
            foreach (var upload in documents)
            {
                var fileId = await _fileStorage.SaveAsync(
                    upload.Content, upload.FileName, upload.ContentType, upload.Description, innerCt);
                fileRefs.Add(FileReference.Create(fileId));
            }

            var actorId = _currentUser.UserId!.Value;
            submittal.SubmitRevision(
                actorId,
                DateTimeOffset.UtcNow,
                project.DefaultReviewPeriodDays,
                fileRefs);

            var currentRevision = submittal.CurrentRevision;

            _logger.LogInformation(
                "Submittal {SubmittalId} revision {RevisionNumber} submitted by {ActorUserId}",
                submittalId, currentRevision.RevisionNumber, actorId);

            return new SubmitRevisionResult
            {
                SubmittalId = submittal.Id,
                RevisionId = currentRevision.Id,
                RevisionNumber = currentRevision.RevisionNumber,
                ReturnByDate = currentRevision.ReturnByDate!.Value
            };
        }, ct);
    }

    // ── Write — review workflow ─────────────────────────────────────

    public async Task AssignReviewerAsync(
        Guid submittalId, Guid reviewerUserId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var reviewer = await _users.GetByIdAsync(reviewerUserId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Users.Entities.User), reviewerUserId);

            if (reviewer.Role != UserRole.TechnicalReviewer)
                throw new InvariantViolationException(
                    "The assigned user must have the TechnicalReviewer role.");

            if (reviewer.Status != UserStatus.Active)
                throw new InvariantViolationException("Cannot assign a deactivated reviewer.");

            var isMember = await _projects.IsMemberAsync(submittal.ProjectId, reviewerUserId, innerCt);
            if (!isMember)
                throw new InvariantViolationException(
                    "The reviewer must be a member of the submittal's project.");

            var actorId = _currentUser.UserId!.Value;
            submittal.AssignReviewer(reviewerUserId, actorId, DateTimeOffset.UtcNow);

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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var reviewer = await _users.GetByIdAsync(newReviewerUserId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Users.Entities.User), newReviewerUserId);

            if (reviewer.Role != UserRole.TechnicalReviewer)
                throw new InvariantViolationException(
                    "The new reviewer must have the TechnicalReviewer role.");

            if (reviewer.Status != UserStatus.Active)
                throw new InvariantViolationException("Cannot reassign to a deactivated reviewer.");

            var isMember = await _projects.IsMemberAsync(submittal.ProjectId, newReviewerUserId, innerCt);
            if (!isMember)
                throw new InvariantViolationException(
                    "The reviewer must be a member of the submittal's project.");

            var actorId = _currentUser.UserId!.Value;
            submittal.ReassignReviewer(newReviewerUserId, actorId, DateTimeOffset.UtcNow, reason);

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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var actorId = _currentUser.UserId!.Value;
            submittal.RecordDecision(actorId, decision, comments, DateTimeOffset.UtcNow);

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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var actorId = _currentUser.UserId!.Value;
            submittal.Acknowledge(actorId, comments, DateTimeOffset.UtcNow);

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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            submittal.SetPlannedReturnByDate(plannedDate);

            _logger.LogInformation(
                "Planned Return-By date set on submittal {SubmittalId} by {ActorUserId}",
                submittalId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task OverrideReturnByDateAsync(
        Guid submittalId, DateOnly newDate, string? reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var actorId = _currentUser.UserId!.Value;
            submittal.OverrideReturnByDate(newDate, reason, actorId, DateTimeOffset.UtcNow);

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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var actorId = _currentUser.UserId!.Value;
            submittal.Withdraw(reason, actorId, DateTimeOffset.UtcNow);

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
            var submittal = await _repository.GetByIdAsync(submittalId, innerCt)
                ?? throw new NotFoundException(nameof(Submittal), submittalId);

            var actorId = _currentUser.UserId!.Value;
            submittal.Abandon(reason, actorId, DateTimeOffset.UtcNow);

            _logger.LogInformation(
                "Submittal {SubmittalId} abandoned by {ActorUserId}", submittalId, actorId);
            return true;
        }, ct);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private void EnsureAuthenticated()
    {
        if (!_currentUser.IsAuthenticated)
            throw new AuthorizationException("Authentication required.");
    }

    private void EnsureInRole(UserRole required)
    {
        var role = _currentUser.Role;
        if (role != required)
            throw new AuthorizationException(
                $"Operation requires role '{required}'; current role is '{role?.ToString() ?? "none"}'.");
    }
}