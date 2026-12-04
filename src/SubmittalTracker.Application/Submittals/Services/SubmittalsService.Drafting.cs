using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Dtos;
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

/// <summary>
/// Draft-phase concern of <see cref="SubmittalsService"/>: creating a submittal
/// and managing documents on its initial revision before submission.
/// </summary>
public sealed partial class SubmittalsService
{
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

    // ── Create-authorization helpers ────────────────────────────────

    /// <summary>
    /// Loads the project for a create-submittal operation and verifies the caller
    /// is authorized. CROSS-010 membership is checked <em>before</em> project state,
    /// so non-members cannot probe status by observing error differences.
    /// </summary>
    private async Task<ProjectDetailsDto> GetActiveProjectForSubmissionAsync(
    Guid projectId, Guid actorId, CancellationToken ct)
    {
        // Membership first. A nonexistent project has no membership rows, so a
        // non-member gets AuthorizationException regardless of project existence —
        // no leak of existence via error type.
        if (!await _projects.IsMemberAsync(projectId, actorId, ct))
            throw new AuthorizationException(
                "You must be a member of the project to create a submittal.");

        var project = await LoadProjectAsync(projectId, ct);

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
}