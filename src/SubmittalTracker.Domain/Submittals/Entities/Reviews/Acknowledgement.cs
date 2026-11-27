using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Submittals.Entities.Reviews;

/// <summary>
/// Immutable record of a Submitter's acknowledgement of an Approved-as-Noted
/// decision. Created inside <see cref="Revisions.Revision.CreateAcknowledgement"/>
/// as the closure gate that moves the submittal to Closed (TR-FR-057).
/// Never updated or deleted once persisted.
/// </summary>
public sealed class Acknowledgement : BaseEntity
{
    public Guid RevisionId { get; private set; }
    public Guid AcknowledgedByUserId { get; private set; }
    public DateTimeOffset AcknowledgedAt { get; private set; }
    public string? Comments { get; private set; }

    private Acknowledgement()
    {}

    internal Acknowledgement(
        Guid revisionId,
        Guid acknowledgedByUserId,
        DateTimeOffset acknowledgedAt,
        string? comments) : base()
    {
        Guard.NotEmpty(revisionId, "Revision id");
        Guard.NotEmpty(acknowledgedByUserId, "Acknowledging user id");

        RevisionId = revisionId;
        AcknowledgedByUserId = acknowledgedByUserId;
        AcknowledgedAt = acknowledgedAt;
        Comments = comments?.Trim();
    }
}