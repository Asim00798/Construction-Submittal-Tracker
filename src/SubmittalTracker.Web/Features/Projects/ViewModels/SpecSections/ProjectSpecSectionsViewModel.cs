using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Web.Features.Projects.ViewModels.Details;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.ViewModels.SpecSections;

public sealed class ProjectSpecSectionsViewModel
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public IReadOnlyList<ProjectSpecSectionItemViewModel> SelectedSections { get; init; } = Array.Empty<ProjectSpecSectionItemViewModel>();
    public IReadOnlyList<ProjectSpecSectionItemViewModel> AvailableSections { get; init; } = Array.Empty<ProjectSpecSectionItemViewModel>();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}