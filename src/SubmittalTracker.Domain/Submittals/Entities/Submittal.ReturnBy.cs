using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Return-By concern of <see cref="Submittal"/>: setting a planned Return-By date
/// before submission, and overriding the Return-By date on a submitted revision.
/// </summary>
public sealed partial class Submittal
{
    // ── Business Operations ─────────────────────────────────────────

    public void OverrideReturnByDate(
        DateOnly newDate,
        string? reason,
        Guid overriddenByUserId,
        DateTimeOffset at)
    {
        EnsureReturnByDateCanBeOverridden();

        CurrentRevision.OverrideReturnByDate(
            newDate,
            reason,
            overriddenByUserId,
            at);
    }

    /// <summary>
    /// Sets a planned Return-By date on the current revision before submission.
    /// The planned date takes precedence over the computed date at submission time (CROSS-012).
    /// Only valid while the submittal is in Draft — after first submission, use
    /// <see cref="OverrideReturnByDate"/> instead.
    /// </summary>
    public void SetPlannedReturnByDate(DateOnly plannedDate)
    {
        EnsurePlannedReturnByDateCanBeSet();

        CurrentRevision.SetPlannedReturnByDate(plannedDate);
    }

    // ── Business Rule Guards ────────────────────────────────────────

    /// <summary>
    /// The Return-By date can only be overridden while Submitted or UnderReview.
    /// </summary>
    private void EnsureReturnByDateCanBeOverridden()
    {
        if (Status != SubmittalStatus.Submitted &&
            Status != SubmittalStatus.UnderReview)
        {
            throw new InvalidStateTransitionException(
                "Can only override the Return-By date while Submitted or UnderReview.");
        }
    }

    /// <summary>
    /// A planned Return-By date can only be set while the initial revision
    /// is still in Draft (before first submission).
    /// </summary>
    private void EnsurePlannedReturnByDateCanBeSet()
    {
        if (Status != SubmittalStatus.Draft)
            throw new InvalidStateTransitionException(
                "Cannot set a planned Return-By date after the initial revision has been submitted.");
    }
}