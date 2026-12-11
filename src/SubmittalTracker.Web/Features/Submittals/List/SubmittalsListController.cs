using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Submittals.List;

/// <summary>Read-only actions — any authenticated user who is a project member.</summary>
public sealed class SubmittalsListController : Controller
{
    private const int PageSize = 20;
    private const int DropdownPageSize = 500;

    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICompanyQueryService _companyRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalsListController(
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ISpecSectionQueryService specSectionRead,
        ICompanyQueryService companyRead,
        ICurrentUserService currentUser)
    {
        _read = read;
        _projectRead = projectRead;
        _specSectionRead = specSectionRead;
        _companyRead = companyRead;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, Guid? projectId, Guid? specSectionId, Guid? companyId,
        SubmittalStatus? statusFilter, bool? overdue, Guid? reviewerUserId, bool? nonTerminal,
        int page = 1, CancellationToken ct = default)
    {
        // Step 1 — Build the data-scoped filter from query-string parameters.
        var filter = BuildScopedFilter(
            searchTerm, projectId, specSectionId, companyId,
            statusFilter, overdue, reviewerUserId, nonTerminal);

        // Step 2 — Query the paginated list.
        var result = await QueryPagedAsync(filter, page, ct);

        // Step 3 — Load auxiliary data for row enrichment (project names, detail
        //          aggregates for Return-By computation).
        var enrichment = await LoadRowEnrichmentAsync(result.Items, ct);

        // Step 4 — Map list items to view models with computed Return-By/overdue state.
        var items = MapListItems(result.Items, enrichment);

        // Step 5 — Load filter dropdown options and render.
        return await RenderListViewAsync(
            searchTerm, projectId, specSectionId, companyId, statusFilter, overdue,
            items, result, ct);
    }

    // ── Helpers — filtering ────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Index — assembles the filter with data-scoping applied.
    /// System Administrators bypass member scoping (read-only per ADR-0005);
    /// all other roles see only submittals in projects they belong to.
    /// </summary>
    private SubmittalListFilter BuildScopedFilter(
        string? searchTerm, Guid? projectId, Guid? specSectionId, Guid? companyId,
        SubmittalStatus? statusFilter, bool? overdue, Guid? reviewerUserId, bool? nonTerminal)
    {
        var isAdmin = _currentUser.Role == UserRole.SystemAdministrator;

        return new SubmittalListFilter
        {
            SearchTerm = searchTerm,
            ProjectId = projectId,
            SpecSectionId = specSectionId,
            ResponsibleCompanyId = companyId,
            Status = statusFilter,
            Overdue = overdue,
            ReviewerUserId = reviewerUserId,
            NonTerminalOnly = nonTerminal,
            MemberUserId = isAdmin ? null : _currentUser.UserId!.Value
        };
    }

    /// <summary>
    /// Step 2 of GET Index — queries the paginated submittal list.
    /// </summary>
    private Task<PagedResult<SubmittalListItemDto>> QueryPagedAsync(
        SubmittalListFilter filter, int page, CancellationToken ct)
        => _read.ListAsync(filter, page, PageSize, ct);

    // ── Helpers — row enrichment ──────────────────────────────────

    /// <summary>
    /// Bundle of auxiliary data needed to render each row: the resolved submittal
    /// detail aggregates (for Return-By computation) and a project-name lookup.
    /// </summary>
    private sealed record RowEnrichment(
        Dictionary<Guid, SubmittalDetailsDto?> DetailsBySubmittalId,
        Dictionary<Guid, string> ProjectNamesById);

    /// <summary>
    /// Step 3 of GET Index — loads auxiliary data for row enrichment.
    /// <para>
    /// <b>⚠️ CRITICAL — verify at runtime:</b> the original code loaded details in
    /// parallel via <c>Task.WhenAll</c>. EF Core's <c>DbContext</c> is not thread-safe —
    /// concurrent queries against the same scoped context typically throw
    /// <c>InvalidOperationException</c>. This refactor uses a sequential loop,
    /// which is correct against any DbContext configuration. If the original
    /// parallel version was in production and working, that indicates
    /// <c>ISubmittalQueryService.GetByIdAsync</c> creates its own DbContext per
    /// call — verify before reverting.
    /// </para>
    /// <para>
    /// <b>Performance note:</b> this performs N+1 queries (one detail load per row).
    /// The proper fix is to add <c>ReturnByDate</c> and <c>ProjectName</c> to
    /// <see cref="SubmittalListItemDto"/>, eliminating the per-row detail load
    /// entirely. Flagged for the Application-layer cleanup pass.
    /// </para>
    /// </summary>
    private async Task<RowEnrichment> LoadRowEnrichmentAsync(
        IReadOnlyList<SubmittalListItemDto> items, CancellationToken ct)
    {
        var details = new Dictionary<Guid, SubmittalDetailsDto?>(items.Count);
        foreach (var item in items)
        {
            details[item.SubmittalId] = await _read.GetByIdAsync(item.SubmittalId, ct);
        }

        var projectNames = await LoadProjectNamesAsync(items, ct);

        return new RowEnrichment(details, projectNames);
    }

    /// <summary>
    /// Loads project names for the distinct projects appearing in the current page.
    /// One query per distinct project — bounded by <see cref="PageSize"/> (20) and
    /// by how many distinct projects appear on a single page.
    /// </summary>
    private async Task<Dictionary<Guid, string>> LoadProjectNamesAsync(
        IReadOnlyList<SubmittalListItemDto> items, CancellationToken ct)
    {
        var map = new Dictionary<Guid, string>();
        foreach (var projectId in items.Select(i => i.ProjectId).Distinct())
        {
            var project = await _projectRead.GetByIdAsync(projectId, ct);
            if (project is not null) map[projectId] = project.Name;
        }
        return map;
    }

    // ── Helpers — row mapping ─────────────────────────────────────

    /// <summary>
    /// Step 4 of GET Index — maps each list DTO to its view model, computing
    /// Return-By date from the corresponding detail aggregate and setting the
    /// overdue flag when (a) Return-By has passed AND (b) status is Submitted
    /// or UnderReview (the only states where overdue is meaningful).
    /// </summary>
    private static List<SubmittalListItemViewModel> MapListItems(
        IReadOnlyList<SubmittalListItemDto> items, RowEnrichment enrichment)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var viewModels = new List<SubmittalListItemViewModel>(items.Count);

        foreach (var item in items)
        {
            var detail = enrichment.DetailsBySubmittalId.GetValueOrDefault(item.SubmittalId);
            var currentRevision = detail?.Revisions
                .FirstOrDefault(r => r.RevisionId == detail.CurrentRevisionId);
            var returnByDate = currentRevision?.ReturnByDate;

            var isOverdue = returnByDate.HasValue
                && returnByDate.Value < today
                && (item.Status == SubmittalStatus.Submitted
                    || item.Status == SubmittalStatus.UnderReview);

            var projectName = enrichment.ProjectNamesById
                .GetValueOrDefault(item.ProjectId) ?? "(unknown project)";

            viewModels.Add(SubmittalListItemViewModel.From(item, projectName, returnByDate, isOverdue));
        }

        return viewModels;
    }

    // ── Helpers — filter dropdowns + render ──────────────────────

    /// <summary>
    /// Step 5 of GET Index — loads all filter dropdown options and renders the
    /// list view. Three option loads run sequentially (same DbContext); combining
    /// into the render helper keeps the orchestrator step-focused.
    /// </summary>
    private async Task<IActionResult> RenderListViewAsync(
        string? searchTerm, Guid? projectId, Guid? specSectionId, Guid? companyId,
        SubmittalStatus? statusFilter, bool? overdue,
        List<SubmittalListItemViewModel> items,
        PagedResult<SubmittalListItemDto> result,
        CancellationToken ct)
    {
        return View(new SubmittalListViewModel
        {
            SearchTerm = searchTerm,
            ProjectIdFilter = projectId,
            SpecSectionIdFilter = specSectionId,
            CompanyIdFilter = companyId,
            StatusFilter = statusFilter,
            OverdueOnly = overdue,
            Items = items,
            Pager = new PagerInfo
            {
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            },
            Projects = await BuildProjectOptionsAsync(ct),
            Companies = await BuildCompanyOptionsAsync(ct),
            SpecSections = await BuildSpecSectionOptionsAsync(ct)
        });
    }

    private async Task<IReadOnlyList<FilterOption>> BuildProjectOptionsAsync(CancellationToken ct)
    {
        var isAdmin = _currentUser.Role == UserRole.SystemAdministrator;
        var filter = isAdmin
            ? new ProjectListFilter()
            : new ProjectListFilter { MemberUserId = _currentUser.UserId!.Value };

        var projects = await _projectRead.ListAsync(filter, page: 1, pageSize: DropdownPageSize, ct);
        var options = new List<FilterOption> { new(null, "All projects") };
        options.AddRange(projects.Items.Select(p => new FilterOption(p.ProjectId, p.Name)));
        return options;
    }

    private async Task<IReadOnlyList<FilterOption>> BuildCompanyOptionsAsync(CancellationToken ct)
    {
        var companies = await _companyRead.GetActiveAsync(ct);
        var options = new List<FilterOption> { new(null, "All companies") };
        options.AddRange(companies.Select(c => new FilterOption(c.CompanyId, c.Name)));
        return options;
    }

    private async Task<IReadOnlyList<FilterOption>> BuildSpecSectionOptionsAsync(CancellationToken ct)
    {
        var sections = await _specSectionRead.GetActiveAsync(ct);
        var options = new List<FilterOption> { new(null, "All spec sections") };
        options.AddRange(sections.Select(s => new FilterOption(s.SpecSectionId, $"{s.Code} - {s.Title}")));
        return options;
    }
}