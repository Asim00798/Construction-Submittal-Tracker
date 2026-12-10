using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Details.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Controllers;

public sealed class ProjectsDetailsController : Controller
{
    private readonly IProjectQueryService _read;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICurrentUserService _currentUser;

    public ProjectsDetailsController(
        IProjectQueryService read,
        ISpecSectionQueryService specSectionRead,
        ICurrentUserService currentUser)
    {
        _read = read;
        _specSectionRead = specSectionRead;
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
}