using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Revision-collection concern of <see cref="Submittal"/>: seeding the initial
/// revision on construction, and resolving the current revision (persisted case
/// via <see cref="CurrentRevisionId"/>, pre-persist case via highest-numbered).
/// </summary>
public sealed partial class Submittal
{
    // ── Current Revision Access ─────────────────────────────────────

    /// <summary>
    /// The submittal's current revision — the one the aggregate is currently
    /// operating on. Resolves in one of two ways:
    /// <list type="bullet">
    ///   <item><b>Persisted case:</b> the revision whose Id equals <see cref="CurrentRevisionId"/>.</item>
    ///   <item><b>Pre-persist case:</b> the highest-numbered revision, used between
    ///   construction and the first SaveChanges (before EF populates the FK).</item>
    /// </list>
    /// </summary>
    /// <exception cref="PreconditionFailedException">
    /// The persisted Id does not match any owned revision, or the submittal has no revisions.
    /// </exception>
    public Revision CurrentRevision =>
        HasPersistedCurrentRevision
            ? GetPersistedCurrentRevision()
            : GetLatestRevision();

    // ── Initialization ──────────────────────────────────────────────

    /// <summary>
    /// Creates and registers the initial revision.
    /// </summary>
    private void InitializeFirstRevision()
    {
        var initialRevision = Revision.CreateInitial(Id);

        _revisions.Add(initialRevision);

        // Deliberately do NOT set CurrentRevisionId here.
        // EF Core will populate it via the three-step insert pattern
        // after both Submittals and Revisions rows exist.
        // The CurrentRevision getter handles the null case in-memory.
    }

    // ── Resolution Helpers ──────────────────────────────────────────

    /// <summary>
    /// True once EF Core has populated <see cref="CurrentRevisionId"/> after insert.
    /// False between construction and the first SaveChanges (circular-FK three-step insert).
    /// </summary>
    private bool HasPersistedCurrentRevision => CurrentRevisionId.HasValue;

    /// <summary>
    /// Persisted case: resolve the revision by the FK value EF assigned.
    /// </summary>
    /// <exception cref="PreconditionFailedException">
    /// The Id points at a revision not owned by this submittal — indicates data corruption.
    /// </exception>
    private Revision GetPersistedCurrentRevision()
    {
        var revisionId = CurrentRevisionId!.Value;
        var revision = FindRevisionById(revisionId);

        if (revision is null)
            throw new PreconditionFailedException(
                $"Current revision {revisionId} not found on submittal {Id}.");

        return revision;
    }

    /// <summary>
    /// Pre-persist fallback: the highest-numbered revision is the current one by
    /// INV-S-002. Also used defensively if the FK is never populated.
    /// </summary>
    /// <exception cref="PreconditionFailedException">The submittal has no revisions.</exception>
    private Revision GetLatestRevision()
    {
        var latest = _revisions.MaxBy(r => r.RevisionNumber);

        if (latest is null)
            throw new PreconditionFailedException(
                $"Submittal {Id} has no revisions.");

        return latest;
    }

    private Revision? FindRevisionById(Guid revisionId) =>
        _revisions.FirstOrDefault(r => r.Id == revisionId);
}