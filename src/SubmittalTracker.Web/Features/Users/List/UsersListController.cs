using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Users.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Users.List;

[Authorize(Policy = "Admin")]
public sealed class UsersListController : Controller
{
    private readonly IUserQueryService _read;

    public UsersListController(IUserQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, UserRole? roleFilter, UserStatus? statusFilter,
        int page = 1, CancellationToken ct = default)
    {
        var filter = new UserListFilter
        {
            SearchTerm = searchTerm,
            Role = roleFilter,
            Status = statusFilter
        };

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        return View(new UserListViewModel
        {
            SearchTerm = searchTerm,
            RoleFilter = roleFilter,
            StatusFilter = statusFilter,
            Pager = new PagedListViewModel<UserListItemViewModel>
            {
                Items = result.Items.Select(UserListItemViewModel.From).ToList(),
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            }
        });
    }
}