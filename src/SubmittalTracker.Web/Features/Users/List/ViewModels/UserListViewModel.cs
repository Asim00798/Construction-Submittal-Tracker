using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Users.List.ViewModels;

public sealed class UserListViewModel
{
    public string? SearchTerm { get; init; }
    public UserRole? RoleFilter { get; init; }
    public UserStatus? StatusFilter { get; init; }
    public PagedListViewModel<UserListItemViewModel> Pager { get; init; } = null!;
}