using SubmittalTracker.Application.Shared.Files.Dtos;

namespace SubmittalTracker.Web.Features.Submittals.Details.ViewModels;

/// <summary>
/// Context slice for <c>_RevisionCard.cshtml</c>. Carries the pieces of
/// <see cref="SubmittalDetailsViewModel"/> that one revision card needs:
/// the revision itself, the submittal's identity (for download/remove URLs),
/// the metadata dictionary for filename/size lookup, and the remove-document flag.
/// Not a standalone view model — no behavior, no derivation.
/// </summary>
public sealed record RevisionCardContext(
    SubmittalRevisionItemViewModel Revision,
    Guid SubmittalId,
    IReadOnlyDictionary<Guid, FileMetadataDto> DocumentMetadata,
    bool CanRemoveDocument);