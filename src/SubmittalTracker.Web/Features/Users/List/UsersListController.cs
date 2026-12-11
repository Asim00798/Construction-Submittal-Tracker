using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Users.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Users.List;

[Authorize(Policy = "Admin")]
public sealed class UsersListController : Controller
{
    private const int PageSize = 20;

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
        // Step 1 — Build the filter from query-string parameters.
        var filter = BuildFilter(searchTerm, roleFilter, statusFilter);

        // Step 2 — Query the paginated list from the Application service.
        var result = await QueryPagedAsync(filter, page, ct);

        // Step 3 — Render the list view with the echoed filters and mapped pager.
        return RenderListView(searchTerm, roleFilter, statusFilter, result);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Index — assembles the filter from query-string parameters.
    /// </summary>
    private static UserListFilter BuildFilter(
        string? searchTerm, UserRole? roleFilter, UserStatus? statusFilter)
        => new()
        {
            SearchTerm = searchTerm,
            Role = roleFilter,
            Status = statusFilter
        };

    /// <summary>
    /// Step 2 of GET Index — queries the paginated user list.
    /// </summary>
    private Task<PagedResult<UserListItemDto>> QueryPagedAsync(
        UserListFilter filter, int page, CancellationToken ct)
        => _read.ListAsync(filter, page, PageSize, ct);

    /// <summary>
    /// Step 3 of GET Index — renders the list view, echoing filters back so the
    /// form stays populated across GET submissions.
    /// </summary>
    private IActionResult RenderListView(
        string? searchTerm,
        UserRole? roleFilter,
        UserStatus? statusFilter,
        PagedResult<UserListItemDto> result)
    {
        return View(new UserListViewModel
        {
            SearchTerm = searchTerm,
            RoleFilter = roleFilter,
            StatusFilter = statusFilter,
            Pager = BuildPagedViewModel(result)
        });
    }

    /// <summary>
    /// Maps the Application-layer paged result into the Web-layer paged view model.
    /// Same shape as the equivalent helpers in Companies, Projects, and SpecSections
    /// list controllers — extraction candidate for the cleanup pass.
    /// </summary>
    private static PagedListViewModel<UserListItemViewModel> BuildPagedViewModel(
        PagedResult<UserListItemDto> result)
    {
        return new PagedListViewModel<UserListItemViewModel>
        {
            Items = result.Items.Select(UserListItemViewModel.From).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount
        };
    }
}