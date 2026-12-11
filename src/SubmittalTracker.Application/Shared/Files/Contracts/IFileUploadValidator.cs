using SubmittalTracker.Application.Shared.Files.Dtos;

namespace SubmittalTracker.Application.Shared.Files.Contracts;

/// <summary>
/// Validates an uploaded file before it is persisted via
/// <see cref="IFileStorageService"/>. Per File Storage
/// Design v2.0 §7 UF-01 through UF-03: size limit, extension whitelist,
/// and magic-byte verification. A failed validation must not create a
/// storage artifact.
/// </summary>
public interface IFileUploadValidator
{
    /// <summary>
    /// Validates the upload. Throws <c>InvariantViolationException</c>
    /// (mapped to HTTP 400) on rejection.
    /// <para>
    /// <see cref="FileUpload.Content"/> must be seekable — the validator reads
    /// leading bytes to verify magic signatures and resets position so the
    /// caller can pass the same <see cref="FileUpload"/> to
    /// <see cref="IFileStorageService.SaveAsync"/>.
    /// </para>
    /// </summary>
    Task ValidateAsync(FileUpload upload, CancellationToken ct = default);
}