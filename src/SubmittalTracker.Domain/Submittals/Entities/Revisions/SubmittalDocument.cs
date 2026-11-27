using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;

namespace SubmittalTracker.Domain.Submittals.Entities.Revisions;

/// <summary>
/// Represents a document within a submittal revision.
/// </summary>
public sealed class SubmittalDocument : BaseEntity
{
    public Guid RevisionId { get; private set; }
    public FileReference File { get; private set; } = null!;

    //EF Constructor
    private SubmittalDocument()
    {}

    internal SubmittalDocument(
        Guid revisionId,
        FileReference file) : base()
    {
        Guard.NotNull(file, "File reference");
        RevisionId = revisionId;
        File = file;
    }
}