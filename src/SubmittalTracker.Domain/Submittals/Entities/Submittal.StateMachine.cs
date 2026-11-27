using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Internal state-machine machinery of <see cref="Submittal"/>: the single method
/// (<see cref="TransitionTo"/>) that records a status transition and updates the
/// current status, plus the helpers that map a review decision to a target status
/// and set the closure timestamp for terminal outcomes.
/// </summary>
public sealed partial class Submittal
{
    /// <summary>
    /// Records a status transition and updates the current status.
    /// </summary>
    private void TransitionTo(
        SubmittalStatus toStatus,
        Guid byUserId,
        DateTimeOffset at,
        string? reason,
        Revision? revision)
    {
        var transition = new StatusTransition(
            submittalId: Id,
            revisionId: revision?.Id,
            fromStatus: Status,
            toStatus: toStatus,
            changedByUserId: byUserId,
            changedAt: at,
            reason: reason);

        _statusTransitions.Add(transition);
        Status = toStatus;
    }

    /// <summary>
    /// Determines the submittal status resulting from a review decision.
    /// </summary>
    private static SubmittalStatus GetTargetStatus(ReviewDecision decision)
    {
        return decision switch
        {
            ReviewDecision.Approved => SubmittalStatus.Approved,
            ReviewDecision.ApprovedAsNoted => SubmittalStatus.AwaitingAcknowledgement,
            ReviewDecision.ReviseAndResubmit => SubmittalStatus.RevisionRequired,
            ReviewDecision.Rejected => SubmittalStatus.Rejected,
            _ => throw new InvariantViolationException($"Unknown decision: {decision}.")
        };
    }

    /// <summary>
    /// Sets the closure timestamp when the resulting status is terminal.
    /// </summary>
    private void CloseIfTerminalStatus(
        SubmittalStatus status,
        DateTimeOffset at)
    {
        if (status == SubmittalStatus.Approved ||
            status == SubmittalStatus.Rejected)
        {
            ClosedAt = at;
        }
    }
}