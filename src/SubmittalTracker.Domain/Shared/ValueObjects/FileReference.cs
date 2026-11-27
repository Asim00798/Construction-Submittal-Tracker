using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Shared.ValueObjects;

public sealed record FileReference
{
    public Guid FileId { get; }

    // EF Constructor
    private FileReference()
    {
    }

    private FileReference(Guid fileId)
    {
        FileId = fileId;
    }

    public static FileReference Create(Guid fileId)
    {
        if (fileId == Guid.Empty)
            throw new ValueObjectValidationException(
                "File ID cannot be empty.");

        return new FileReference(fileId);
    }
}