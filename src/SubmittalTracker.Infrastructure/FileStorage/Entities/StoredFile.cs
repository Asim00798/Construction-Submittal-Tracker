namespace SubmittalTracker.Infrastructure.FileStorage.Entities;

/// <summary>
/// Persistence record for an uploaded file's metadata. Domain entities reference files
/// via <c>FileReference</c> (Guid FileId only); this entity holds the metadata that
/// the file storage capability requires.
/// <para>
/// Public class with an internal constructor: EF Core's <c>IEntityTypeConfiguration&lt;StoredFile&gt;</c>
/// requires the type to be public (CS0051), but construction is gated to Infrastructure
/// via the internal constructor. Mirrors the pattern used for audit entities.
/// </para>
/// </summary>
public sealed class StoredFile
{
    public Guid FileId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string StoragePath { get; private set; } = null!;
    public string? FileDescription { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }

    private StoredFile() { }

    internal StoredFile(
        Guid fileId,
        string fileName,
        string contentType,
        long sizeBytes,
        string storagePath,
        string? fileDescription,
        DateTimeOffset createdAt,
        Guid? createdByUserId)
    {
        FileId = fileId;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        StoragePath = storagePath;
        FileDescription = fileDescription;
        CreatedAt = createdAt;
        CreatedByUserId = createdByUserId;
    }
}