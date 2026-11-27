using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Submittals.Entities.Audit;

/// <summary>
/// Immutable audit record of a change to a revision's Return-By date.
/// Created inside <see cref="Revisions.Revision.OverrideReturnByDate"/> per ADR-0011.
/// Never updated or deleted once persisted.
/// </summary>
internal sealed class ReturnByOverride : BaseEntity
{
    public Guid RevisionId { get; private set; }
    public DateOnly? PriorReturnByDate { get; private set; }
    public DateOnly NewReturnByDate { get; private set; }
    public string? Reason { get; private set; }
    public Guid OverriddenByUserId { get; private set; }
    public DateTimeOffset OverriddenAt { get; private set; }

    private ReturnByOverride()
    {}

    public ReturnByOverride(
        Guid revisionId,
        DateOnly? priorReturnByDate,
        DateOnly newReturnByDate,
        string? reason,
        Guid overriddenByUserId,
        DateTimeOffset overriddenAt) : base()
    {
        Guard.NotEmpty(revisionId, "Revision id");
        Guard.NotEmpty(overriddenByUserId, "Overriding user id");
        EnsureDateDiffersFromPrior(priorReturnByDate, newReturnByDate);

        RevisionId = revisionId;
        PriorReturnByDate = priorReturnByDate;
        NewReturnByDate = newReturnByDate;
        Reason = reason?.Trim();
        OverriddenByUserId = overriddenByUserId;
        OverriddenAt = overriddenAt;
    }

    // ── Guards ──────────────────────────────────────────────────────

    /// <summary>
    /// An override must actually change the date; recording a no-op override
    /// would pollute the audit trail without conveying any information.
    /// </summary>
    private static void EnsureDateDiffersFromPrior(DateOnly? prior, DateOnly newDate)
    {
        if (prior.HasValue && prior.Value == newDate)
            throw new InvariantViolationException(
                "New Return-By date must differ from the prior date.");
    }
}