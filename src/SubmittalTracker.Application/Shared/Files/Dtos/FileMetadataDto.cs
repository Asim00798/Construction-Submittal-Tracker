namespace SubmittalTracker.Application.Shared.Files.Dtos;

/// <summary>
/// Metadata for a stored file, returned by <c>IFileStorageService.GetMetadataAsync</c>.
/// Per File Storage Design v2.0 §3.
/// </summary>
public sealed record FileMetadataDto(
    Guid FileId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string StoragePath,
    string? Description,
    DateTimeOffset CreatedAt,
    Guid? CreatedByUserId);