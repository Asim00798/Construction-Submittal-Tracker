namespace SubmittalTracker.Application.Shared.Files.Dtos;

/// <summary>
/// A single file upload request.
/// </summary>
public sealed record FileUpload(
    Stream Content,
    string FileName,
    string ContentType,
    long? Length = null,
    string? Description = null);