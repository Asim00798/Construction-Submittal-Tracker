using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Details.ViewModels;
using SubmittalTracker.Web.Features.Projects.SpecSections.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Projects.SpecSections;

public sealed class ProjectsSpecSectionsController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public ProjectsSpecSectionsController(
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

}