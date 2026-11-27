using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Reviews;

namespace SubmittalTracker.Domain.Submittals.Entities.Revisions;

/// <summary>
/// Represents a specific revision of a submittal, managing its documents,
/// submission details, review assignment, Return-By dates, and acknowledgement.
/// </summary>
public sealed class Revision : BaseEntity
{
    private readonly List<SubmittalDocument> _documents = new();
    private readonly List<ReturnByOverride> _returnByOverrides = new();

    public Guid SubmittalId { get; private set; }
    public int RevisionNumber { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public DateOnly? ReturnByDate { get; private set; }
    public DateOnly? PlannedReturnByDate { get; private set; }

    public Review? Review { get; private set; }
    public Acknowledgement? Acknowledgement { get; private set; }

    public IReadOnlyCollection<SubmittalDocument> Documents => _documents;

    internal IReadOnlyCollection<ReturnByOverride> ReturnByOverrides => _returnByOverrides;

    private Revision()
    { }

    private Revision(Guid submittalId, int revisionNumber) : base()
    {
        SubmittalId = submittalId;
        RevisionNumber = revisionNumber;
    }

    // ── Factory Methods ─────────────────────────────────────────────

    internal static Revision CreateInitial(Guid submittalId)
    {
        return new Revision(submittalId, revisionNumber: 1);
    }

    internal static Revision CreateNext(Guid submittalId, int revisionNumber)
    {
        EnsureValidSubsequentRevisionNumber(revisionNumber);

        return new Revision(submittalId, revisionNumber);
    }

    // ── Business Operations ─────────────────────────────────────────

    /// <summary>
    /// Sets a planned Return-By date on this revision. Only valid before submission.
    /// The planned date takes precedence over the computed date at submission time
    /// (CROSS-012). Intended to be invoked via <c>Submittal.SetPlannedReturnByDate</c>,
    /// which enforces the submittal-level Draft precondition.
    /// </summary>
    internal void SetPlannedReturnByDate(DateOnly plannedDate)
    {
        EnsureNotSubmittedForPlannedReturnByDate();

        PlannedReturnByDate = plannedDate;
    }

    /// <summary>
    /// Marks this revision as submitted and computes its Return-By date.
    /// If a planned Return-By date was set before submission, it is used as-is
    /// (CROSS-012). Otherwise the Return-By date is
    /// <paramref name="submittedAt"/> + <paramref name="projectDefaultReviewPeriodDays"/>
    /// calendar days, with the submission date counted as day zero.
    /// </summary>
    internal void MarkSubmitted(
        DateTimeOffset submittedAt,
        Guid byUserId,
        int projectDefaultReviewPeriodDays)
    {
        Guard.NotEmpty(byUserId, "Submitting user id");
        EnsureNotAlreadySubmitted();
        EnsureHasDocuments();

        Guard.GreaterThanOrEqual(
            projectDefaultReviewPeriodDays,
            minimum: 1,
            fieldName: "Project review period");

        var computedReturnByDate = DateOnly
            .FromDateTime(submittedAt.UtcDateTime)
            .AddDays(projectDefaultReviewPeriodDays);

        var effectiveReturnByDate = PlannedReturnByDate ?? computedReturnByDate;

        EnsureReturnByDateNotBeforeSubmission(effectiveReturnByDate, submittedAt);

        SubmittedAt = submittedAt;
        SubmittedByUserId = byUserId;
        ReturnByDate = effectiveReturnByDate;

        // Consumed into ReturnByDate above; clears it to satisfy INV-R-004
        // (PlannedReturnByDate is non-null only before submission).
        PlannedReturnByDate = null;  
    }

    internal void AssignReviewer(
        Guid reviewerUserId,
        Guid assignedByUserId,
        DateTimeOffset at)
    {
        EnsureSubmittedForReviewerAssignment();
        EnsureReviewerNotAlreadyAssigned();

        Review = new Review(reviewerUserId, assignedByUserId, at);
    }

    internal void OverrideReturnByDate(
        DateOnly newDate,
        string? reason,
        Guid overriddenByUserId,
        DateTimeOffset at)
    {
        EnsureSubmittedForReturnByOverride();
        EnsureReturnByDateNotBeforeSubmission(newDate, SubmittedAt!.Value);
        EnsureReturnByDateChanged(newDate);

        _returnByOverrides.Add(new ReturnByOverride(
            Id, ReturnByDate, newDate, reason, overriddenByUserId, at));

        ReturnByDate = newDate;
    }

    internal void AddDocument(FileReference file)
    {
        EnsureDocumentsCanBeModifiedForAddition();

        _documents.Add(new SubmittalDocument(Id, file));
    }

    internal void RemoveDocument(Guid documentId)
    {
        EnsureDocumentsCanBeModifiedForRemoval();

        var document = _documents.FirstOrDefault(d => d.Id == documentId);

        if (document is null)
            throw new PreconditionFailedException(
                $"Document {documentId} does not belong to this revision.");

        _documents.Remove(document);
    }

    internal void CreateAcknowledgement(
        Guid acknowledgedByUserId,
        string? comments,
        DateTimeOffset at)
    {
        EnsureNotAlreadyAcknowledged();

        Acknowledgement = new Acknowledgement(
            Id, acknowledgedByUserId, at, comments);
    }

    // ── Business Rule Guards ────────────────────────────────────────

    /// <summary>
    /// Subsequent revisions must start from revision number 2.
    /// </summary>
    private static void EnsureValidSubsequentRevisionNumber(int revisionNumber)
    {
        if (revisionNumber < 2)
            throw new InvariantViolationException(
                "Subsequent revision number must be >= 2.");
    }

    /// <summary>
    /// A planned Return-By date can only be set before submission.
    /// </summary>
    private void EnsureNotSubmittedForPlannedReturnByDate()
    {
        if (SubmittedAt is not null)
            throw new InvalidStateTransitionException(
                "Cannot set a planned Return-By date on a submitted revision.");
    }

    /// <summary>
    /// A revision can only be submitted once.
    /// </summary>
    private void EnsureNotAlreadySubmitted()
    {
        if (SubmittedAt is not null)
            throw new InvalidStateTransitionException(
                "Revision is already submitted.");
    }

    /// <summary>
    /// A revision must contain at least one document before submission.
    /// </summary>
    private void EnsureHasDocuments()
    {
        if (!_documents.Any())
            throw new InvariantViolationException(
                "Cannot submit a revision without at least one document.");
    }

    /// <summary>
    /// A Return-By date cannot precede the submission date.
    /// </summary>
    private static void EnsureReturnByDateNotBeforeSubmission(
        DateOnly returnByDate,
        DateTimeOffset submittedAt)
    {
        if (returnByDate < DateOnly.FromDateTime(submittedAt.UtcDateTime))
            throw new InvariantViolationException(
                "Return-By date cannot be earlier than the submission date.");
    }

    /// <summary>
    /// A reviewer can only be assigned after the revision has been submitted.
    /// </summary>
    private void EnsureSubmittedForReviewerAssignment()
    {
        if (SubmittedAt is null)
            throw new InvalidStateTransitionException(
                "Cannot assign a reviewer to an unsubmitted revision.");
    }

    /// <summary>
    /// Only one reviewer can be assigned to a revision at a time.
    /// </summary>
    private void EnsureReviewerNotAlreadyAssigned()
    {
        if (Review is not null)
            throw new InvalidStateTransitionException(
                "A reviewer is already assigned to this revision.");
    }

    /// <summary>
    /// A Return-By date can only be overridden after submission.
    /// </summary>
    private void EnsureSubmittedForReturnByOverride()
    {
        if (SubmittedAt is null)
            throw new InvalidStateTransitionException(
                "Cannot override the Return-By date on an unsubmitted revision.");
    }

    /// <summary>
    /// An overridden Return-By date must differ from the current date.
    /// </summary>
    private void EnsureReturnByDateChanged(DateOnly newDate)
    {
        if (ReturnByDate == newDate)
            throw new InvariantViolationException(
                "New Return-By date must differ from the current one.");
    }

    /// <summary>
    /// Documents cannot be added after submission.
    /// </summary>
    private void EnsureDocumentsCanBeModifiedForAddition()
    {
        if (SubmittedAt is not null)
            throw new InvalidStateTransitionException(
                "Cannot add documents to a submitted revision.");
    }

    /// <summary>
    /// Documents cannot be removed after submission.
    /// </summary>
    private void EnsureDocumentsCanBeModifiedForRemoval()
    {
        if (SubmittedAt is not null)
            throw new InvalidStateTransitionException(
                "Cannot remove documents from a submitted revision.");
    }

    /// <summary>
    /// A revision can only be acknowledged once.
    /// </summary>
    private void EnsureNotAlreadyAcknowledged()
    {
        if (Acknowledgement is not null)
            throw new InvalidStateTransitionException(
                "This revision has already been acknowledged.");
    }
}