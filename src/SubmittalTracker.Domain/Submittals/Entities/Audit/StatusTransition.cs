using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Domain.Submittals.Entities.Audit;

/// <summary>
/// Immutable audit record of a Submittal status change.
/// Created inside the Submittal lifecycle methods (SubmitRevision, AssignReviewer,
/// RecordDecision, Acknowledge, Withdraw, Abandon) per ADR-0011.
/// Never updated or deleted once persisted.
/// </summary>
public sealed class StatusTransition : BaseEntity
{
    public Guid SubmittalId { get; private set; }
    public Guid? RevisionId { get; private set; }
    public SubmittalStatus FromStatus { get; private set; }
    public SubmittalStatus ToStatus { get; private set; }
    public Guid ChangedByUserId { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }
    public string? Reason { get; private set; }

    private StatusTransition()
    {
    }

    public StatusTransition(
        Guid submittalId,
        Guid? revisionId,
        SubmittalStatus fromStatus,
        SubmittalStatus toStatus,
        Guid changedByUserId,
        DateTimeOffset changedAt,
        string? reason) : base()
    {
        Guard.NotEmpty(submittalId, "Submittal id");
        Guard.NotEmpty(changedByUserId, "Changing user id");
        EnsureStatusesDiffer(fromStatus, toStatus);
        EnsureReasonProvidedForVoluntaryTermination(toStatus, reason);

        SubmittalId = submittalId;
        RevisionId = revisionId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        ChangedAt = changedAt;
        Reason = reason?.Trim();
    }

    // ── Guards ──────────────────────────────────────────────────────

    /// <summary>
    /// A status transition must actually change status; recording a no-op
    /// transition would corrupt the derived-status invariant (INV-S-007).
    /// </summary>
    private static void EnsureStatusesDiffer(SubmittalStatus from, SubmittalStatus to)
    {
        if (from == to)
            throw new InvariantViolationException(
                "From and To status must differ.");
    }

    /// <summary>
    /// Withdrawn and Abandoned are voluntary submitter terminations and
    /// require a recorded reason for audit traceability (INV-ST-001).
    /// Other transitions do not require a reason.
    /// </summary>
    private static void EnsureReasonProvidedForVoluntaryTermination(
        SubmittalStatus to, string? reason)
    {
        var requiresReason = to is SubmittalStatus.Withdrawn or SubmittalStatus.Abandoned;

        if (requiresReason && string.IsNullOrWhiteSpace(reason))
            throw new InvariantViolationException(
                "A reason is required for Withdrawn and Abandoned transitions.");
    }
}