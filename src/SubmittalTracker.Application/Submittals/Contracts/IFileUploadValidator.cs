namespace SubmittalTracker.Application.Submittals.Contracts;

/// <summary>
/// Validates an uploaded file before it is persisted via
/// <see cref="Shared.Contracts.IFileStorageService"/>. Per File Storage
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
    /// <paramref name="content"/> must be seekable — the validator reads
    /// leading bytes to verify magic signatures and resets position so the
    /// caller can pass the stream to <c>IFileStorageService.SaveAsync</c>.
    /// </para>
    /// </summary>
    Task ValidateAsync(
        Stream content,
        string fileName,
        string? declaredContentType,
        long? declaredSizeBytes = null,
        CancellationToken ct = default);
}