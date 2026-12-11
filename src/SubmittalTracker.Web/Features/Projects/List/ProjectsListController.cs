using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Projects.List;

public sealed class ProjectsListController : Controller
{
    private const int PageSize = 20;

    private readonly IProjectQueryService _read;
    private readonly ICurrentUserService _currentUser;

    public ProjectsListController(
        IProjectQueryService read,
        ICurrentUserService currentUser)
    {
        _read = read;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, ProjectStatus? statusFilter,
        int page = 1, CancellationToken ct = default)
    {
        // Step 1 — Build the data-scoped filter from query-string parameters.
        var filter = BuildScopedFilter(searchTerm, statusFilter);

        // Step 2 — Query the paginated list from the Application service.
        var result = await QueryPagedAsync(filter, page, ct);

        // Step 3 — Render the list view with the echoed filters and mapped pager.
        return RenderListView(searchTerm, statusFilter, result);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Read action: no short-circuit contract. All steps are pure transformations;
    // failures propagate to GlobalExceptionMiddleware.

    /// <summary>
    /// Step 1 of GET Index — assembles the filter, applying data-scoping rules:
    /// <list type="bullet">
    ///   <item><b>System Administrator</b> — no member filter; sees all projects
    ///   (read-only per ADR-0005).</item>
    ///   <item><b>All other roles</b> — filtered to projects the caller is a
    ///   member of (data scoping, not authorization — mutations are still gated by
    ///   the Application layer per CROSS-010).</item>
    /// </list>
    /// </summary>
    /// <param name="searchTerm">Free-text search across project number and name.</param>
    /// <param name="statusFilter">Optional status filter (Active, Archived).</param>
    /// <returns>The data-scoped filter to pass to the query service.</returns>
    private ProjectListFilter BuildScopedFilter(string? searchTerm, ProjectStatus? statusFilter)
    {
        var isAdmin = _currentUser.Role == UserRole.SystemAdministrator;

        return new ProjectListFilter
        {
            SearchTerm = searchTerm,
            Status = statusFilter,
            MemberUserId = isAdmin ? null : _currentUser.UserId!.Value
        };
    }

    /// <summary>
    /// Step 2 of GET Index — queries the paginated project list from the Application
    /// service. Page size is fixed at <see cref="PageSize"/> so the UI stays
    /// predictable.
    /// </summary>
    /// <param name="filter">The filter built in step 1.</param>
    /// <param name="page">The 1-based page number from the query string.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The paged result from the query service.</returns>
    private Task<PagedResult<ProjectListItemDto>> QueryPagedAsync(
        ProjectListFilter filter,
        int page,
        CancellationToken ct)
        => _read.ListAsync(filter, page, PageSize, ct);

    /// <summary>
    /// Step 3 of GET Index — renders the list view. Echoes the current filter values
    /// back to the view so the filter form stays populated across GET submissions.
    /// </summary>
    /// <param name="searchTerm">The original search term, echoed back to the view.</param>
    /// <param name="statusFilter">The original status filter, echoed back to the view.</param>
    /// <param name="result">The paged result from step 2.</param>
    /// <returns>The rendered list view.</returns>
    private IActionResult RenderListView(
        string? searchTerm,
        ProjectStatus? statusFilter,
        PagedResult<ProjectListItemDto> result)
    {
        return View(new ProjectListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter,
            Pager = BuildPagedViewModel(result)
        });
    }

    /// <summary>
    /// Maps the Application-layer paged result into the Web-layer paged view model.
    /// Same shape as <c>CompaniesListController.BuildPagedViewModel</c> — extraction
    /// candidate for the cleanup pass.
    /// </summary>
    /// <param name="result">The paged result from the query service.</param>
    /// <returns>A paged view model ready for the pager partial.</returns>
    private static PagedListViewModel<ProjectListItemViewModel> BuildPagedViewModel(
        PagedResult<ProjectListItemDto> result)
    {
        return new PagedListViewModel<ProjectListItemViewModel>
        {
            Items = result.Items.Select(ProjectListItemViewModel.From).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount
        };
    }
}