using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Projects.List;

public sealed class ProjectsListController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ICurrentUserService _currentUser;

    public ProjectsListController(
        IProjectsService write,
        IProjectQueryService read,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, ProjectStatus? statusFilter,
        int page = 1, CancellationToken ct = default)
    {
        // Data scoping: non-admin sees only projects they are members of. Admin sees
        // all (read-only for CRUD per ADR-0005; writes still gated by Application).
        var filter = new ProjectListFilter
        {
            SearchTerm = searchTerm,
            Status = statusFilter,
            MemberUserId = _currentUser.Role == UserRole.SystemAdministrator
                ? null
                : _currentUser.UserId!.Value
        };

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        return View(new ProjectListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter,
            Pager = new PagedListViewModel<ProjectListItemViewModel>
            {
                Items = result.Items.Select(ProjectListItemViewModel.From).ToList(),
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            }
        });
    }
}