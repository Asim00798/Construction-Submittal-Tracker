using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.ViewModels.AddMember;
using SubmittalTracker.Web.Features.Projects.ViewModels.Archive;
using SubmittalTracker.Web.Features.Projects.ViewModels.Create;
using SubmittalTracker.Web.Features.Projects.ViewModels.Details;
using SubmittalTracker.Web.Features.Projects.ViewModels.Edit;
using SubmittalTracker.Web.Features.Projects.ViewModels.List;
using SubmittalTracker.Web.Features.Projects.ViewModels.SpecSections;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Controllers;

public sealed class ProjectsController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public ProjectsController(
        IProjectsService write,
        IProjectQueryService read,
        ISpecSectionQueryService specSectionRead,
        IUserQueryService userRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _specSectionRead = specSectionRead;
        _userRead = userRead;
        _currentUser = currentUser;
    }

    // ── Helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// True when the caller is a System Administrator (bypasses project membership
    /// checks per ADR-0005). Non-admin: check project membership.
    /// </summary>
    private async Task<bool> CanReadProjectAsync(Guid projectId, CancellationToken ct)
    {
        if (_currentUser.Role == UserRole.SystemAdministrator) return true;
        return await _read.IsMemberAsync(projectId, _currentUser.UserId!.Value, ct);
    }

    // ── List / details ──────────────────────────────────────────────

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

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        if (!await CanReadProjectAsync(id, ct))
            return NotFound();

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var members = await _read.GetMembersAsync(id, ct);
        var specSections = await _specSectionRead.GetForProjectAsync(id, ct);

        return View(ProjectDetailsViewModel.From(dto, members, specSections));
    }

    // ── Create ──────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Create() => View(new ProjectCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "PM")]
    public async Task<IActionResult> Create(ProjectCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _write.CreateProjectAsync(new CreateProjectRequest
        {
            Number = model.Number,
            Name = model.Name,
            DefaultReviewPeriodDays = model.DefaultReviewPeriodDays
        }, ct);

        TempData["Success"] = $"Project '{model.Name}' created.";
        return RedirectToAction(nameof(Details), new { id = result.ProjectId });
    }

    // ── Edit ────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
        => await RenderEditAsync(id, null, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, ProjectEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderEditAsync(id, model.DefaultReviewPeriodDays, ct);

        await _write.ChangeReviewPeriodAsync(id, model.DefaultReviewPeriodDays, ct);

        TempData["Success"] = "Review period updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> RenderEditAsync(Guid id, int? attemptedDays, CancellationToken ct)
    {
        if (!await CanReadProjectAsync(id, ct))
            return NotFound();

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View("Edit", new ProjectEditViewModel
        {
            ProjectId = dto.ProjectId,
            Number = dto.Number,
            Name = dto.Name,
            DefaultReviewPeriodDays = attemptedDays ?? dto.DefaultReviewPeriodDays
        });
    }

    // ── Members ─────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> AddMember(Guid id, CancellationToken ct)
        => await RenderAddMemberAsync(id, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(Guid id, Guid userId, CancellationToken ct)
    {
        if (userId == Guid.Empty)
        {
            ModelState.AddModelError("userId", "Select a user.");
            return await RenderAddMemberAsync(id, ct);
        }

        await _write.AddMemberAsync(id, userId, ct);
        TempData["Success"] = "Member added.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken ct)
    {
        await _write.RemoveMemberAsync(id, userId, ct);
        TempData["Success"] = "Member removed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> RenderAddMemberAsync(Guid id, CancellationToken ct)
    {
        if (!await CanReadProjectAsync(id, ct))
            return NotFound();

        var project = await _read.GetByIdAsync(id, ct);
        if (project is null) return NotFound();

        var usersResult = await _userRead.ListAsync(
            new UserListFilter { Status = UserStatus.Active }, page: 1, pageSize: 500, ct);

        var memberIds = project.MemberIds.ToHashSet();
        var available = usersResult.Items
            .Where(u => !memberIds.Contains(u.UserId))
            .OrderBy(u => u.DisplayName)
            .Select(u => new AvailableUserViewModel
            {
                UserId = u.UserId,
                DisplayName = u.DisplayName,
                Email = u.Email,
                RoleLabel = RoleLabelFormatter.Format(u.Role)
            })
            .ToList();

        return View("AddMember", new ProjectAddMemberViewModel
        {
            ProjectId = id,
            ProjectName = project.Name,
            AvailableUsers = available,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Projects", "/Projects"),
                BreadcrumbItem.Link(project.Name, $"/Projects/Details/{id}"),
                BreadcrumbItem.Current("Add member")
            }
        });
    }

    // ── Spec sections ───────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> SpecSections(Guid id, CancellationToken ct)
    {
        if (!await CanReadProjectAsync(id, ct))
            return NotFound();

        var project = await _read.GetByIdAsync(id, ct);
        if (project is null) return NotFound();

        var selected = await _specSectionRead.GetForProjectAsync(id, ct);
        var allActive = await _specSectionRead.GetActiveAsync(ct);
        var selectedIds = selected.Select(s => s.SpecSectionId).ToHashSet();
        var available = allActive.Where(s => !selectedIds.Contains(s.SpecSectionId)).ToList();

        return View(new ProjectSpecSectionsViewModel
        {
            ProjectId = id,
            ProjectName = project.Name,
            SelectedSections = selected.Select(ProjectSpecSectionItemViewModel.From).ToList(),
            AvailableSections = available.Select(ProjectSpecSectionItemViewModel.From).ToList(),
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Projects", "/Projects"),
                BreadcrumbItem.Link(project.Name, $"/Projects/Details/{id}"),
                BreadcrumbItem.Current("Spec sections")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectSpecSection(Guid id, Guid specSectionId, CancellationToken ct)
    {
        await _write.SelectSpecSectionAsync(id, specSectionId, ct);
        TempData["Success"] = "Spec section selected.";
        return RedirectToAction(nameof(SpecSections), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeselectSpecSection(Guid id, Guid specSectionId, CancellationToken ct)
    {
        await _write.DeselectSpecSectionAsync(id, specSectionId, ct);
        TempData["Success"] = "Spec section removed from project.";
        return RedirectToAction(nameof(SpecSections), new { id });
    }

    // ── Archive / reactivate ────────────────────────────────────────

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        if (!await CanReadProjectAsync(id, ct))
            return NotFound();

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View(new ProjectArchiveViewModel
        {
            ProjectId = id,
            Number = dto.Number,
            Name = dto.Name,
            IsArchive = dto.Status == ProjectStatus.Active,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Projects", "/Projects"),
                BreadcrumbItem.Link(dto.Name, $"/Projects/Details/{id}"),
                BreadcrumbItem.Current(dto.Status == ProjectStatus.Active ? "Archive" : "Reactivate")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await _write.ArchiveAsync(id, ct);
        TempData["Success"] = "Project archived.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _write.ReactivateAsync(id, ct);
        TempData["Success"] = "Project reactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}