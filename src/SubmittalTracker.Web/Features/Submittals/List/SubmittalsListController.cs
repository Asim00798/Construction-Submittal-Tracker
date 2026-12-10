using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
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
        var isAdmin = _currentUser.Role == UserRole.SystemAdministrator;

        var filter = new SubmittalListFilter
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

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        // Batch-fetch all detail aggregates in parallel to compute Return-By dates.
        // Note: SubmittalListItemDto does not currently carry ReturnByDate, so a
        // per-row detail load is required. Parallelizing cuts wall-clock latency to
        // roughly one round trip; the true fix is to extend the list DTO in Application.
        var detailResults = await Task.WhenAll(
            result.Items.Select(s => _read.GetByIdAsync(s.SubmittalId, ct)));
        var detailMap = result.Items
            .Select((s, i) => (s.SubmittalId, Detail: detailResults[i]))
            .ToDictionary(x => x.SubmittalId, x => x.Detail);

        // Reuse the project dropdown options for per-row project names — one query
        // instead of one per item.
        var projectOptions = await BuildProjectOptionsAsync(isAdmin, ct);
        var projectNames = projectOptions
            .Where(o => o.Value.HasValue)
            .ToDictionary(o => o.Value!.Value, o => o.Label);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var items = new List<SubmittalListItemViewModel>(result.Items.Count);
        foreach (var s in result.Items)
        {
            var dto = detailMap.GetValueOrDefault(s.SubmittalId);
            var currentRev = dto?.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
            var returnBy = currentRev?.ReturnByDate;
            var isOverdue = returnBy.HasValue
                && returnBy.Value < today
                && (s.Status == SubmittalStatus.Submitted || s.Status == SubmittalStatus.UnderReview);

            items.Add(SubmittalListItemViewModel.From(
                s,
                projectNames.GetValueOrDefault(s.ProjectId) ?? "(unknown project)",
                returnBy,
                isOverdue));
        }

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
            Projects = projectOptions,
            Companies = await BuildCompanyOptionsAsync(ct),
            SpecSections = await BuildSpecSectionOptionsAsync(ct)
        });
    }

    
    // ── Shared helpers ──────────────────────────────────────────────

    private async Task<IReadOnlyList<FilterOption>> BuildProjectOptionsAsync(
        bool isAdmin, CancellationToken ct)
    {
        var filter = isAdmin
            ? new ProjectListFilter()
            : new ProjectListFilter { MemberUserId = _currentUser.UserId!.Value };

        var projects = await _projectRead.ListAsync(filter, page: 1, pageSize: 500, ct);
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

    internal static string FormatType(SubmittalType type) => type switch
    {
        SubmittalType.ShopDrawing => "Shop Drawing",
        SubmittalType.ProductData => "Product Data",
        SubmittalType.Sample => "Sample",
        SubmittalType.Mockup => "Mockup",
        SubmittalType.OAndM => "O&M Manual",
        SubmittalType.Warranty => "Warranty",
        SubmittalType.Certification => "Certification",
        _ => type.ToString()
    };

    internal static string FormatStatus(SubmittalStatus status) => status switch
    {
        SubmittalStatus.Draft => "Draft",
        SubmittalStatus.Submitted => "Submitted",
        SubmittalStatus.UnderReview => "Under Review",
        SubmittalStatus.Approved => "Approved",
        SubmittalStatus.AwaitingAcknowledgement => "Awaiting Acknowledgement",
        SubmittalStatus.Closed => "Closed",
        SubmittalStatus.RevisionRequired => "Revision Required",
        SubmittalStatus.Rejected => "Rejected",
        SubmittalStatus.Withdrawn => "Withdrawn",
        SubmittalStatus.Abandoned => "Abandoned",
        _ => status.ToString()
    };
}