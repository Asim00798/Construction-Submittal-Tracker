using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

/// <summary>
/// Review-workflow concern of <see cref="SubmittalsService"/>: reviewer assignment
/// and reassignment, decision recording, and acknowledgement of an Approved-as-Noted
/// decision.
/// </summary>
public sealed partial class SubmittalsService
{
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
}