using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Users.ViewModels.Deactivate;

public sealed class UserDeactivateViewModel
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}