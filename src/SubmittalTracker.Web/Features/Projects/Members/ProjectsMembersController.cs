using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.AddMember.ViewModels;
using SubmittalTracker.Web.Shared.Formatters;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Projects.Members;

public sealed class ProjectsMembersController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public ProjectsMembersController(
        IProjectsService write,
        IProjectQueryService read,
        IUserQueryService userRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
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
}