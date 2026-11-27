using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Voluntary termination concern of <see cref="Submittal"/>: withdrawal from Draft
/// and abandonment from RevisionRequired. Both are submitter-driven closures that
/// move the submittal to a terminal status.
/// </summary>
public sealed partial class Submittal
{
    // ── Business Operations ─────────────────────────────────────────

    public void Withdraw(
        string reason,
        Guid withdrawnByUserId,
        DateTimeOffset at)
    {
        EnsureCanBeWithdrawn();
        EnsureWithdrawalReasonProvided(reason);

        TransitionTo(
            SubmittalStatus.Withdrawn,
            withdrawnByUserId,
            at,
            reason,
            null);

        ClosedAt = at;
    }

    public void Abandon(
        string reason,
        Guid abandonedByUserId,
        DateTimeOffset at)
    {
        EnsureCanBeAbandoned();
        EnsureAbandonmentReasonProvided(reason);

        TransitionTo(
            SubmittalStatus.Abandoned,
            abandonedByUserId,
            at,
            reason,
            null);

        ClosedAt = at;
    }

    // ── Business Rule Guards ────────────────────────────────────────

    /// <summary>
    /// A submittal can only be withdrawn while in Draft.
    /// </summary>
    private void EnsureCanBeWithdrawn()
    {
        if (Status != SubmittalStatus.Draft)
            throw new InvalidStateTransitionException(
                $"Can only withdraw from Draft; current status is {Status}.");
    }

    /// <summary>
    /// A withdrawal reason is required.
    /// </summary>
    private static void EnsureWithdrawalReasonProvided(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvariantViolationException(
                "A withdrawal reason is required.");
    }

    /// <summary>
    /// A submittal can only be abandoned while in RevisionRequired.
    /// </summary>
    private void EnsureCanBeAbandoned()
    {
        if (Status != SubmittalStatus.RevisionRequired)
            throw new InvalidStateTransitionException(
                $"Can only abandon from RevisionRequired; current status is {Status}.");
    }

    /// <summary>
    /// An abandonment reason is required.
    /// </summary>
    private static void EnsureAbandonmentReasonProvided(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvariantViolationException(
                "An abandonment reason is required.");
    }
}