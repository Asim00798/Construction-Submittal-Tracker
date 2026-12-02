using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

/// <summary>
/// Submission concern of <see cref="SubmittalsService"/>: submitting the initial
/// revision, and creating &amp; submitting a subsequent revision after a
/// Revise-and-Resubmit decision.
/// </summary>
public sealed partial class SubmittalsService
{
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

    // ── Submission helpers ──────────────────────────────────────────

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
                upload.Content, upload.FileName, upload.ContentType, upload.Length, ct);
        }
    }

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
}