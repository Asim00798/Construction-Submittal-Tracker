using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Submittals.Details.ViewModels;

public sealed class SubmittalDetailsViewModel
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string TypeLabel { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }

    public string ProjectName { get; init; } = string.Empty;
    public string SpecSectionDisplay { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;
    public Guid ProjectId { get; init; }
    public Guid CurrentRevisionId { get; init; }

    /// <summary>
    /// Metadata (filename, size, type) keyed by FileId for every document
    /// referenced by any revision of this submittal.
    /// </summary>
    public IReadOnlyDictionary<Guid, FileMetadataDto> DocumentMetadata { get; init; }
        = new Dictionary<Guid, FileMetadataDto>();

    public IReadOnlyList<SubmittalRevisionItemViewModel> Revisions { get; init; } = Array.Empty<SubmittalRevisionItemViewModel>();
    public IReadOnlyList<SubmittalAuditItemViewModel> AuditTrail { get; init; } = Array.Empty<SubmittalAuditItemViewModel>();

    public SubmittalActionFlags Actions { get; init; } = new();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}