using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Archive.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Projects.Archive;

public sealed class ProjectsArchiveController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public ProjectsArchiveController(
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