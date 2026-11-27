using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Submittals.Entities.Audit;

/// <summary>
/// Immutable audit record of a change to a review's assigned reviewer.
/// Created inside <see cref="Reviews.Review.Reassign"/> per ADR-0011.
/// Never updated or deleted once persisted.
/// </summary>
internal sealed class ReviewReassignment : BaseEntity
{
    public Guid ReviewId { get; private set; }
    public Guid PriorReviewerUserId { get; private set; }
    public Guid NewReviewerUserId { get; private set; }
    public Guid ReassignedByUserId { get; private set; }
    public DateTimeOffset ReassignedAt { get; private set; }
    public string? Reason { get; private set; }

    private ReviewReassignment()
    {}

    public ReviewReassignment(
        Guid reviewId,
        Guid priorReviewerUserId,
        Guid newReviewerUserId,
        Guid reassignedByUserId,
        DateTimeOffset reassignedAt,
        string? reason) : base()
    {
        Guard.NotEmpty(reviewId, "Review id");
        Guard.NotEmpty(priorReviewerUserId, "Prior reviewer id");
        Guard.NotEmpty(newReviewerUserId, "New reviewer id");
        Guard.NotEmpty(reassignedByUserId, "Reassigning user id");
        EnsureReviewerChanged(priorReviewerUserId, newReviewerUserId);

        ReviewId = reviewId;
        PriorReviewerUserId = priorReviewerUserId;
        NewReviewerUserId = newReviewerUserId;
        ReassignedByUserId = reassignedByUserId;
        ReassignedAt = reassignedAt;
        Reason = reason?.Trim();
    }

    // ── Guards ──────────────────────────────────────────────────────

    /// <summary>
    /// A reassignment must actually change the reviewer; recording a no-op
    /// reassignment would pollute the audit trail without conveying any information.
    /// </summary>
    private static void EnsureReviewerChanged(Guid prior, Guid next)
    {
        if (prior == next)
            throw new InvariantViolationException(
                "New reviewer must differ from the prior reviewer.");
    }
}