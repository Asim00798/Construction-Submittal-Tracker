using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Archive.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Projects.Archive;

[Authorize(Policy = "PM")]
public sealed class ProjectsArchiveController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ICurrentUserService _currentUser;

    public ProjectsArchiveController(
        IProjectsService write,
        IProjectQueryService read,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _currentUser = currentUser;
    }

    // ── GET: render archive/reactivate confirmation ─────────────────

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        return RenderArchiveConfirmation(project!);
    }

    // ── POST: archive ───────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await PerformArchiveAsync(id, ct);
        return RedirectToProjectDetailsWithSuccess(id, "Project archived.");
    }

    // ── POST: reactivate ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await PerformReactivateAsync(id, ct);
        return RedirectToProjectDetailsWithSuccess(id, "Project reactivated.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Archive — authorizes the caller and resolves the project.
    /// Non-members get 404 (data scoping). System Administrators bypass per ADR-0005.
    /// </summary>
    private async Task<(ProjectDetailsDto? Project, IActionResult? NotFound)> ResolveAuthorizedProjectAsync(
        Guid id,
        CancellationToken ct)
    {
        if (!await CanReadProjectAsync(id, ct))
            return (null, NotFound());

        var dto = await _read.GetByIdAsync(id, ct);
        return dto is null
            ? (null, NotFound())
            : (dto, null);
    }

    private async Task<bool> CanReadProjectAsync(Guid projectId, CancellationToken ct)
    {
        if (_currentUser.Role == UserRole.SystemAdministrator) return true;
        return await _read.IsMemberAsync(projectId, _currentUser.UserId!.Value, ct);
    }

    private IActionResult RenderArchiveConfirmation(ProjectDetailsDto project)
    {
        var isArchive = project.Status == ProjectStatus.Active;
        return View(new ProjectArchiveViewModel
        {
            ProjectId = project.ProjectId,
            Number = project.Number,
            Name = project.Name,
            IsArchive = isArchive,
            Breadcrumbs = BuildArchiveBreadcrumbs(project, isArchive)
        });
    }

    private static IReadOnlyList<BreadcrumbItem> BuildArchiveBreadcrumbs(
        ProjectDetailsDto project,
        bool isArchive)
    {
        return new[]
        {
            BreadcrumbItem.Link("Projects", "/Projects"),
            BreadcrumbItem.Link(project.Name, $"/Projects/Details/{project.ProjectId}"),
            BreadcrumbItem.Current(isArchive ? "Archive" : "Reactivate")
        };
    }

    private Task PerformArchiveAsync(Guid id, CancellationToken ct)
        => _write.ArchiveAsync(id, ct);

    private Task PerformReactivateAsync(Guid id, CancellationToken ct)
        => _write.ReactivateAsync(id, ct);

    private IActionResult RedirectToProjectDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "ProjectsDetails", new { id });
    }
}