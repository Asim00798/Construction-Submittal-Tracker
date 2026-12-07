using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.ViewModels.AddMember;

public sealed class ProjectAddMemberViewModel
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public IReadOnlyList<AvailableUserViewModel> AvailableUsers { get; init; } = Array.Empty<AvailableUserViewModel>();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}