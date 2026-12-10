using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Companies.Archive.ViewModels;

public sealed class CompanyArchiveViewModel
{
    public Guid CompanyId { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool IsArchive { get; init; }

    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}