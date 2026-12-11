using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.AddMember.ViewModels;
using SubmittalTracker.Web.Shared.Formatters;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Projects.Members;

public sealed class ProjectsMembersController : Controller
{
    private const int UserPageSize = 500;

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

    // ── GET: render add-member form ─────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> AddMember(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the project, or short-circuit to NotFound.
        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Load candidate users (active, not-yet-members) and render the form.
        return await RenderAddMemberFormAsync(project!, ct);
    }

    // ── POST: add member ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(Guid id, Guid userId, CancellationToken ct)
    {
        // Step 1 — Reject empty selection and re-render the form with an error.
        if (await RejectEmptySelectionAsync(id, userId, ct) is { } selectionError) return selectionError;

        // Step 2 — Persist the membership via the Application service.
        await AddMemberAsync(id, userId, ct);

        // Step 3 — Confirm and redirect to the project's detail page.
        return RedirectToProjectDetailsWithSuccess(id, "Member added.");
    }

    // ── POST: remove member ─────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken ct)
    {
        // Step 1 — Persist the membership removal via the Application service.
        await RemoveMemberAsync(id, userId, ct);

        // Step 2 — Confirm and redirect to the project's detail page.
        return RedirectToProjectDetailsWithSuccess(id, "Member removed.");
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract on GET and POST AddMember: helpers return null on
    // success (pipeline continues) or a non-null IActionResult on failure. POST
    // RemoveMember has no branching — always redirects.

    /// <summary>
    /// Authorizes the caller and resolves the project.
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

    /// <summary>
    /// Membership check per ADR-0005: System Administrators bypass project
    /// membership; all other roles must be project members.
    /// </summary>
    private async Task<bool> CanReadProjectAsync(Guid projectId, CancellationToken ct)
    {
        if (_currentUser.Role == UserRole.SystemAdministrator) return true;
        return await _read.IsMemberAsync(projectId, _currentUser.UserId!.Value, ct);
    }

    /// <summary>
    /// Step 1 of POST AddMember — re-renders the form when the user did not select
    /// a target user. Combines validation (empty check) with re-render (form state
    /// preserved), which is why it returns <see cref="IActionResult"/> rather than
    /// a simple boolean.
    /// </summary>
    /// <param name="id">The project ID from the route.</param>
    /// <param name="userId">The selected user's ID from the form.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A re-rendered form view with a validation error when <paramref name="userId"/>
    /// is empty, or <c>null</c> when valid and the pipeline should continue.
    /// </returns>
    private async Task<IActionResult?> RejectEmptySelectionAsync(
        Guid id,
        Guid userId,
        CancellationToken ct)
    {
        if (userId != Guid.Empty) return null;

        ModelState.AddModelError("userId", "Select a user.");

        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        return await RenderAddMemberFormAsync(project!, ct);
    }

    /// <summary>
    /// Step 2 of GET AddMember, and the re-render path of POST AddMember — loads
    /// candidate users (active, not-yet-members) and renders the form. The list
    /// is filtered and ordered in memory because the Application query returns
    /// the full active-user list (bounded at <see cref="UserPageSize"/>) and the
    /// membership filter depends on the project's member IDs — a join the query
    /// service doesn't expose. For hundreds of users this is cheap; if the tenant
    /// grows to thousands, the filter should move into the Application query.
    /// </summary>
    /// <param name="project">The resolved project (non-null).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The add-member form view.</returns>
    private async Task<IActionResult> RenderAddMemberFormAsync(ProjectDetailsDto project, CancellationToken ct)
    {
        var availableUsers = await LoadAvailableUsersAsync(project, ct);

        return View("AddMember", new ProjectAddMemberViewModel
        {
            ProjectId = project.ProjectId,
            ProjectName = project.Name,
            AvailableUsers = availableUsers,
            Breadcrumbs = BuildAddMemberBreadcrumbs(project)
        });
    }

    /// <summary>
    /// Loads the active users who are not yet members of the project, sorted by
    /// display name. Two queries: (a) the full active-user list, (b) the project's
    /// member IDs (already on the resolved project DTO — no separate query needed).
    /// </summary>
    /// <param name="project">The resolved project (carries the member ID set).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The candidate users as view models.</returns>
    private async Task<IReadOnlyList<AvailableUserViewModel>> LoadAvailableUsersAsync(
        ProjectDetailsDto project,
        CancellationToken ct)
    {
        var activeUsers = await _userRead.ListAsync(
            new UserListFilter { Status = UserStatus.Active },
            page: 1,
            pageSize: UserPageSize,
            ct);

        var memberIds = project.MemberIds.ToHashSet();

        return activeUsers.Items
            .Where(u => !memberIds.Contains(u.UserId))
            .OrderBy(u => u.DisplayName)
            .Select(MapToAvailableUserViewModel)
            .ToList();
    }

    /// <summary>
    /// Maps a user DTO to the select-list view model used by the add-member form.
    /// </summary>
    private static AvailableUserViewModel MapToAvailableUserViewModel(UserListItemDto user)
    {
        return new AvailableUserViewModel
        {
            UserId = user.UserId,
            DisplayName = user.DisplayName,
            Email = user.Email,
            RoleLabel = RoleLabelFormatter.Format(user.Role)
        };
    }

    /// <summary>
    /// Builds the breadcrumb trail for the add-member page:
    /// Projects → {project name} → Add member.
    /// </summary>
    private static IReadOnlyList<BreadcrumbItem> BuildAddMemberBreadcrumbs(ProjectDetailsDto project)
    {
        return new[]
        {
            BreadcrumbItem.Link("Projects", "/Projects"),
            BreadcrumbItem.Link(project.Name, $"/Projects/Details/{project.ProjectId}"),
            BreadcrumbItem.Current("Add member")
        };
    }

    /// <summary>
    /// Step 2 of POST AddMember — delegates the membership add to the Application
    /// service, which enforces <c>EnsureInRole(ProjectManager)</c>,
    /// <c>EnsureCallerIsProjectMemberAsync</c> (CROSS-010), and the target-user
    /// active-state check.
    /// </summary>
    private Task AddMemberAsync(Guid id, Guid userId, CancellationToken ct)
        => _write.AddMemberAsync(id, userId, ct);

    /// <summary>
    /// Step 1 of POST RemoveMember — delegates the membership remove to the
    /// Application service. Removal of a reviewer currently under review is not
    /// blocked here — the Application layer's reviewer-deactivation rule
    /// (CROSS-008) applies to <em>user deactivation</em>, not membership removal,
    /// and current design allows removing a reviewer mid-cycle (the review just
    /// stays assigned; only reassignment changes the reviewer).
    /// </summary>
    private Task RemoveMemberAsync(Guid id, Guid userId, CancellationToken ct)
        => _write.RemoveMemberAsync(id, userId, ct);

    /// <summary>
    /// Step 3 of POST AddMember / step 2 of POST RemoveMember — sets the success
    /// flash message and redirects to the project's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> both redirects previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>ProjectsDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToProjectDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "ProjectsDetails", new { id });
    }
}