using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.ViewModels.Archive;

public sealed class ProjectArchiveViewModel
{
    public Guid ProjectId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsArchive { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}