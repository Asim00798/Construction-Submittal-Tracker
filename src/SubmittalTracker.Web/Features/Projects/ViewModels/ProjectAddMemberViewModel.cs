using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.ViewModels;

public sealed class ProjectAddMemberViewModel
{
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public IReadOnlyList<AvailableUserViewModel> AvailableUsers { get; init; } = Array.Empty<AvailableUserViewModel>();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}

public sealed class AvailableUserViewModel
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string RoleLabel { get; init; } = string.Empty;
}