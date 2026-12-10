using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Create.ViewModels;
using SubmittalTracker.Web.Features.Projects.Details.ViewModels;
using SubmittalTracker.Web.Features.Projects.Edit.ViewModels;
using SubmittalTracker.Web.Features.Projects.List.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Edit;

public sealed class ProjectsEditController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public ProjectsEditController(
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
}