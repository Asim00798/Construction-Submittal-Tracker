using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Submission concern of <see cref="Submittal"/>: submitting a revision for review,
/// managing documents on the draft revision, and creating subsequent revisions
/// after a Revise-and-Resubmit decision.
/// </summary>
public sealed partial class Submittal
{
    // ── Business Operations ─────────────────────────────────────────

    /// <summary>
    /// Submits a revision for review.
    /// For the initial revision (Draft status), documents must already be attached via
    /// <see cref="AddDocument"/>; the documents parameter is ignored.
    /// For a subsequent revision (RevisionRequired status), the documents parameter must
    /// be non-empty — a new revision is created and populated atomically with those documents.
    /// <para>
    /// The revision's Return-By date is computed inside the domain (CROSS-012): if a
    /// planned Return-By date was set via <see cref="SetPlannedReturnByDate"/>, it is used;
    /// otherwise the date is <paramref name="submittedAt"/> + <paramref name="projectDefaultReviewPeriodDays"/>
    /// calendar days (submission date counted as day zero).
    /// </para>
    /// </summary>
    public void SubmitRevision(
        Guid byUserId,
        DateTimeOffset submittedAt,
        int projectDefaultReviewPeriodDays,
        IReadOnlyList<FileReference>? documents = null)
    {
        if (Status == SubmittalStatus.Draft)
        {
            SubmitInitialRevision(byUserId, submittedAt, projectDefaultReviewPeriodDays);
            return;
        }

        if (Status == SubmittalStatus.RevisionRequired)
        {
            SubmitSubsequentRevision(
                byUserId,
                submittedAt,
                projectDefaultReviewPeriodDays,
                documents);

            return;
        }

        EnsureRevisionCanBeSubmitted();
    }

    /// <summary>
    /// Adds a document to the current draft revision.
    /// Only valid while the submittal is in Draft (initial revision not yet submitted).
    /// For a new revision after Revise-and-Resubmit, pass documents to <see cref="SubmitRevision"/>
    /// — there is no draft revision to add to while in RevisionRequired.
    /// </summary>
    public void AddDocument(FileReference file)
    {
        EnsureDocumentsCanBeAdded();

        CurrentRevision.AddDocument(file);
    }

    public void RemoveDocument(Guid documentId)
    {
        EnsureDocumentsCanBeRemoved();

        CurrentRevision.RemoveDocument(documentId);
    }

    // ── Revision Submission Workflow ────────────────────────────────

    /// <summary>
    /// Submits the initial revision after its documents have been attached.
    /// </summary>
    private void SubmitInitialRevision(
        Guid byUserId,
        DateTimeOffset submittedAt,
        int projectDefaultReviewPeriodDays)
    {
        var revision = CurrentRevision;

        EnsureCurrentRevisionHasDocuments();

        revision.MarkSubmitted(submittedAt, byUserId, projectDefaultReviewPeriodDays);

        TransitionTo(
            SubmittalStatus.Submitted,
            byUserId,
            submittedAt,
            null,
            revision);
    }

    /// <summary>
    /// Creates and submits a subsequent revision after a ReviseAndResubmit decision.
    /// </summary>
    private void SubmitSubsequentRevision(
        Guid byUserId,
        DateTimeOffset submittedAt,
        int projectDefaultReviewPeriodDays,
        IReadOnlyList<FileReference>? documents)
    {
        EnsureNewRevisionHasDocuments(documents);

        var previousRevision = CurrentRevision;

        EnsurePreviousRevisionRequiresResubmission(previousRevision);

        var nextRevision = CreateNextRevision(previousRevision, documents!);

        nextRevision.MarkSubmitted(submittedAt, byUserId, projectDefaultReviewPeriodDays);

        SetCurrentRevision(nextRevision);

        TransitionTo(
            SubmittalStatus.Submitted,
            byUserId,
            submittedAt,
            null,
            nextRevision);
    }

    /// <summary>
    /// Creates the next revision and attaches its documents.
    /// </summary>
    private Revision CreateNextRevision(
        Revision previousRevision,
        IReadOnlyList<FileReference> documents)
    {
        var nextRevision = Revision.CreateNext(
            Id,
            previousRevision.RevisionNumber + 1);

        AddDocuments(nextRevision, documents);

        return nextRevision;
    }

    /// <summary>
    /// Adds the supplied documents to a revision.
    /// </summary>
    private static void AddDocuments(
        Revision revision,
        IReadOnlyList<FileReference> documents)
    {
        foreach (var document in documents)
            revision.AddDocument(document);
    }

    /// <summary>
    /// Adds a submitted revision to the aggregate and makes it current.
    /// </summary>
    private void SetCurrentRevision(Revision revision)
    {
        _revisions.Add(revision);
        CurrentRevisionId = revision.Id;
    }

    // ── Business Rule Guards ────────────────────────────────────────

    /// <summary>
    /// The initial revision must contain at least one document before submission.
    /// </summary>
    private void EnsureCurrentRevisionHasDocuments()
    {
        if (!CurrentRevision.Documents.Any())
            throw new InvariantViolationException(
                "Cannot submit a revision without at least one document.");
    }

    /// <summary>
    /// A subsequent revision must contain at least one document.
    /// </summary>
    private static void EnsureNewRevisionHasDocuments(
        IReadOnlyList<FileReference>? documents)
    {
        if (documents is null || documents.Count == 0)
            throw new InvariantViolationException(
                "Cannot submit a new revision without at least one document.");
    }

    /// <summary>
    /// A new revision can only be created when the previous review decision
    /// is ReviseAndResubmit.
    /// </summary>
    private static void EnsurePreviousRevisionRequiresResubmission(
        Revision previousRevision)
    {
        if (previousRevision.Review?.Decision != ReviewDecision.ReviseAndResubmit)
            throw new InvalidStateTransitionException(
                "Cannot create a new revision unless the previous decision was ReviseAndResubmit.");
    }

    /// <summary>
    /// A revision can only be submitted while the submittal is Draft
    /// or RevisionRequired.
    /// </summary>
    private void EnsureRevisionCanBeSubmitted()
    {
        throw new InvalidStateTransitionException(
            $"Cannot submit a revision while the submittal is in status {Status}.");
    }

    /// <summary>
    /// Documents can only be added while the initial revision is in Draft.
    /// </summary>
    private void EnsureDocumentsCanBeAdded()
    {
        if (Status != SubmittalStatus.Draft)
            throw new InvalidStateTransitionException(
                "Can only add documents while the initial revision is in Draft. " +
                "For a new revision after Revise-and-Resubmit, provide documents when submitting.");
    }

    /// <summary>
    /// Documents can only be removed while the initial revision is in Draft.
    /// </summary>
    private void EnsureDocumentsCanBeRemoved()
    {
        if (Status != SubmittalStatus.Draft)
            throw new InvalidStateTransitionException(
                "Can only remove documents while the initial revision is in Draft.");
    }
}