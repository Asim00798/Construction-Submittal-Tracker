namespace SubmittalTracker.Application.Submittals.Dtos;

/// <summary>
/// A single document upload for <c>SubmitNewRevisionAsync</c>.
/// The stream is owned by the caller; disposed by the caller after the operation returns.
/// </summary>
public sealed record DocumentUpload(
    Stream Content,
    string FileName,
    string ContentType,
    long? Length = null,
    string? Description = null);