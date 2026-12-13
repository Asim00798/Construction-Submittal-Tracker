
namespace SubmittalTracker.Application.Submittals.Dtos
{
    /// <summary>
    /// Minimal document reference carried in <see cref="RevisionSummaryDto"/>: enough
    /// to build download/remove URLs and look up file metadata, nothing else.
    /// Metadata (filename, size, content type) is loaded separately via
    /// <c>IFileStorageService.GetMetadataAsync</c> and joined in the view.
    /// </summary>
    public sealed record SubmittalDocumentRefDto(
        Guid DocumentId,
        Guid FileId,
        DateTimeOffset UploadedAt);
}
