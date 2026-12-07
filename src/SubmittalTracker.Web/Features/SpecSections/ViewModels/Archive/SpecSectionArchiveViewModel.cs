using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.ViewModels.Archive;

public sealed class SpecSectionArchiveViewModel
{
    public Guid SpecSectionId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public bool IsArchive { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}