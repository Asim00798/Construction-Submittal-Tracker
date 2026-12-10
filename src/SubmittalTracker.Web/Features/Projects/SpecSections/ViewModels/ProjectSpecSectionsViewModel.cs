using SubmittalTracker.Web.Features.Projects.Details.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Projects.SpecSections.ViewModels;

public sealed class ProjectSpecSectionsViewModel
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public IReadOnlyList<ProjectSpecSectionItemViewModel> SelectedSections { get; init; } = Array.Empty<ProjectSpecSectionItemViewModel>();
    public IReadOnlyList<ProjectSpecSectionItemViewModel> AvailableSections { get; init; } = Array.Empty<ProjectSpecSectionItemViewModel>();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}