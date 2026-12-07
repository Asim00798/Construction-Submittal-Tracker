using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Users.ViewModels.List;

public sealed class UserListViewModel
{
    public string? SearchTerm { get; init; }
    public UserRole? RoleFilter { get; init; }
    public UserStatus? StatusFilter { get; init; }
    public PagedListViewModel<UserListItemViewModel> Pager { get; init; } = null!;
}