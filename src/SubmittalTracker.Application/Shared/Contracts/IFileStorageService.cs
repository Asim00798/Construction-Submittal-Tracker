using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Application.Shared.Contracts;

/// <summary>
/// File storage capability. Contract owned by Application; implementation in Infrastructure.
/// Per File Storage Design v2.0 §3.
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Persists the stream to storage and stages the metadata row (via Infrastructure).
    /// Returns the new FileId. Committed when the caller commits the unit of work.
    /// </summary>
    Task<Guid> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        string? description,
        CancellationToken ct = default);

    /// <summary>Returns stored metadata. Throws <c>NotFoundException</c> if absent.</summary>
    Task<FileMetadataDto> GetMetadataAsync(Guid fileId, CancellationToken ct = default);

    /// <summary>Opens the stored file for read. Throws <c>NotFoundException</c> if absent.</summary>
    Task<Stream> OpenReadAsync(Guid fileId, CancellationToken ct = default);

    /// <summary>Idempotent — succeeds silently if the file is already gone.</summary>
    Task DeleteAsync(Guid fileId, CancellationToken ct = default);
}