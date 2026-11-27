using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Submittals.Entities.Audit;

namespace SubmittalTracker.Domain.Submittals.Entities.Reviews;

/// <summary>
/// Evaluation of a specific revision by an assigned Technical Reviewer.
/// Reviewer may be reassigned before a decision is recorded (INV-RR-002 audit trail).
/// Once a decision is recorded, it is immutable (INV-RV-001).
/// </summary>
public sealed class Review : BaseEntity
{
    private readonly List<ReviewReassignment> _reassignments = new();

    public Guid ReviewerUserId { get; private set; }
    public Guid AssignedByUserId { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }
    public ReviewDecision? Decision { get; private set; }
    public string? Comments { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    internal IReadOnlyCollection<ReviewReassignment> Reassignments => _reassignments;

    private Review()
    {
    }

    internal Review(
        Guid reviewerUserId,
        Guid assignedByUserId,
        DateTimeOffset assignedAt) : base()
    {
        Guard.NotEmpty(reviewerUserId, "Reviewer id");
        Guard.NotEmpty(assignedByUserId, "Assigner id");

        ReviewerUserId = reviewerUserId;
        AssignedByUserId = assignedByUserId;
        AssignedAt = assignedAt;
    }

    internal void Reassign(
        Guid newReviewerUserId,
        Guid reassignedByUserId,
        DateTimeOffset at,
        string? reason = null)
    {
        EnsureDecisionNotRecorded("reassign a reviewer");
        Guard.NotEmpty(newReviewerUserId, "New reviewer id");
        Guard.NotEmpty(reassignedByUserId, "Reassigning user id");
        EnsureReviewerChanged(ReviewerUserId, newReviewerUserId);

        _reassignments.Add(new ReviewReassignment(
            Id, ReviewerUserId, newReviewerUserId, reassignedByUserId, at, reason));

        ReviewerUserId = newReviewerUserId;
        AssignedByUserId = reassignedByUserId;
        AssignedAt = at;
    }

    internal void RecordDecision(
        ReviewDecision decision,
        string? comments,
        DateTimeOffset at)
    {
        EnsureDecisionNotRecorded();
        Guard.EnumDefined(decision, "decision");
        EnsureCommentsProvidedWhenRequired(decision, comments);

        Decision = decision;
        Comments = comments?.Trim();
        DecidedAt = at;
    }

    // ── Guards ──────────────────────────────────────────────────────

    /// <summary>
    /// A recorded decision is immutable (INV-RV-001); no further reassignment
    /// or re-decision is permitted once the review has been decided.
    /// </summary>
    private void EnsureDecisionNotRecorded(string? action = null)
    {
        if (Decision is null)
            return;

        throw new InvalidStateTransitionException(
            action is null
                ? "A decision has already been recorded on this review."
                : $"Cannot {action} after a decision has been recorded.");
    }

    /// <summary>
    /// A reassignment must actually change the reviewer; recording a no-op
    /// reassignment would pollute the audit trail without conveying information.
    /// </summary>
    private static void EnsureReviewerChanged(Guid prior, Guid next)
    {
        if (prior == next)
            throw new InvariantViolationException(
                "New reviewer must differ from the current reviewer.");
    }

    /// <summary>
    /// Comments are required for ReviseAndResubmit and Rejected decisions
    /// (INV-RV-002); optional for Approved and ApprovedAsNoted.
    /// </summary>
    private static void EnsureCommentsProvidedWhenRequired(
        ReviewDecision decision, string? comments)
    {
        var requiresComments =
            decision is ReviewDecision.ReviseAndResubmit or ReviewDecision.Rejected;

        if (requiresComments && string.IsNullOrWhiteSpace(comments))
            throw new InvariantViolationException(
                "Comments are required for ReviseAndResubmit and Rejected decisions.");
    }
}