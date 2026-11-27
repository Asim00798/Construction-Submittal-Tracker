using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Entities.Reviews;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Review concern of <see cref="Submittal"/>: reviewer assignment and reassignment,
/// decision recording, and acknowledgement of an Approved-as-Noted decision.
/// </summary>
public sealed partial class Submittal
{
    // ── Business Operations ─────────────────────────────────────────

    public void AssignReviewer(
        Guid reviewerUserId,
        Guid assignedByUserId,
        DateTimeOffset at)
    {
        EnsureReviewerCanBeAssigned();

        var revision = CurrentRevision;

        revision.AssignReviewer(reviewerUserId, assignedByUserId, at);

        TransitionTo(
            SubmittalStatus.UnderReview,
            assignedByUserId,
            at,
            null,
            revision);
    }

    public void ReassignReviewer(
        Guid newReviewerUserId,
        Guid reassignedByUserId,
        DateTimeOffset at,
        string? reason = null)
    {
        EnsureReviewerCanBeReassigned();

        var review = CurrentRevision.Review
            ?? throw new InvalidStateTransitionException(
                "No review exists on the current revision.");

        review.Reassign(newReviewerUserId, reassignedByUserId, at, reason);
    }

    public void RecordDecision(
        Guid reviewerUserId,
        ReviewDecision decision,
        string? comments,
        DateTimeOffset at)
    {
        EnsureDecisionCanBeRecorded();

        var revision = CurrentRevision;
        var review = GetCurrentReview(revision);

        EnsureAssignedReviewer(reviewerUserId, review);

        review.RecordDecision(decision, comments, at);

        var targetStatus = GetTargetStatus(decision);

        TransitionTo(
            targetStatus,
            reviewerUserId,
            at,
            null,
            revision);

        CloseIfTerminalStatus(targetStatus, at);
    }

    public void Acknowledge(
        Guid acknowledgedByUserId,
        string? comments,
        DateTimeOffset at)
    {
        EnsureAcknowledgementCanBeRecorded();

        var revision = CurrentRevision;

        EnsureDecisionCanBeAcknowledged(revision);

        revision.CreateAcknowledgement(acknowledgedByUserId, comments, at);

        TransitionTo(
            SubmittalStatus.Closed,
            acknowledgedByUserId,
            at,
            null,
            revision);

        ClosedAt = at;
    }

    // ── Review Workflow Helpers ──────────────────────────────────────

    /// <summary>
    /// Returns the review associated with the current revision.
    /// </summary>
    private static Review GetCurrentReview(Revision revision)
    {
        return revision.Review
            ?? throw new InvalidStateTransitionException(
                "No review exists on the current revision.");
    }

    // ── Business Rule Guards ────────────────────────────────────────

    /// <summary>
    /// A reviewer can only be assigned while the submittal is Submitted.
    /// </summary>
    private void EnsureReviewerCanBeAssigned()
    {
        if (Status != SubmittalStatus.Submitted)
            throw new InvalidStateTransitionException(
                $"Can only assign a reviewer while Submitted; current status is {Status}.");
    }

    /// <summary>
    /// A reviewer can only be reassigned while the submittal is UnderReview.
    /// </summary>
    private void EnsureReviewerCanBeReassigned()
    {
        if (Status != SubmittalStatus.UnderReview)
            throw new InvalidStateTransitionException(
                "Can only reassign a reviewer while the submittal is UnderReview.");
    }

    /// <summary>
    /// A decision can only be recorded while the submittal is UnderReview.
    /// </summary>
    private void EnsureDecisionCanBeRecorded()
    {
        if (Status != SubmittalStatus.UnderReview)
            throw new InvalidStateTransitionException(
                $"Cannot record a decision while status is {Status}.");
    }

    /// <summary>
    /// Only the assigned reviewer can record a decision.
    /// </summary>
    private static void EnsureAssignedReviewer(
        Guid reviewerUserId,
        Review review)
    {
        if (review.ReviewerUserId != reviewerUserId)
            throw new PreconditionFailedException(
                "Only the assigned reviewer can record a decision.");
    }

    /// <summary>
    /// Acknowledgement can only be recorded while the submittal
    /// is AwaitingAcknowledgement.
    /// </summary>
    private void EnsureAcknowledgementCanBeRecorded()
    {
        if (Status != SubmittalStatus.AwaitingAcknowledgement)
            throw new InvalidStateTransitionException(
                $"Cannot acknowledge while status is {Status}.");
    }

    /// <summary>
    /// Only an ApprovedAsNoted decision can be acknowledged.
    /// </summary>
    private static void EnsureDecisionCanBeAcknowledged(Revision revision)
    {
        if (revision.Review?.Decision != ReviewDecision.ApprovedAsNoted)
            throw new InvariantViolationException(
                "Only an ApprovedAsNoted decision can be acknowledged.");
    }
}