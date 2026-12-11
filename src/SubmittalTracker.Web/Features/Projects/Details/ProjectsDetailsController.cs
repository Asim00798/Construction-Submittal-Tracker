using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Details.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Details;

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

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the project, or short-circuit to NotFound.
        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Load auxiliary data and render the details view.
        return await RenderDetailsViewAsync(project!, ct);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Read action with short-circuit on authorization/resolution. The render
    // step loads two auxiliary collections (members, spec sections) — these
    // are pure sequential queries with no branching, so they live inside the
    // render helper rather than as separate orchestrator steps.

    /// <summary>
    /// Step 1 of GET Details — authorizes the caller and resolves the project.
    /// <para>
    /// Two checks are combined into one step because both result in the same
    /// short-circuit (<see cref="NotFoundResult"/>):
    /// </para>
    /// <list type="bullet">
    ///   <item><b>Membership check</b> — non-members get 404, not 403, to hide
    ///   project existence (data scoping). System Administrators bypass per
    ///   ADR-0005.</item>
    ///   <item><b>Existence check</b> — a valid member requesting a non-existent
    ///   project gets 404.</item>
    /// </list>
    /// </summary>
    /// <param name="id">The project ID from the route.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A tuple of (<c>Project</c>, <c>NotFound</c>) where exactly one is non-null.
    /// </returns>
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
    /// <param name="projectId">The project ID to check.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the caller may read the project.</returns>
    private async Task<bool> CanReadProjectAsync(Guid projectId, CancellationToken ct)
    {
        if (_currentUser.Role == UserRole.SystemAdministrator) return true;
        return await _read.IsMemberAsync(projectId, _currentUser.UserId!.Value, ct);
    }

    /// <summary>
    /// Step 2 of GET Details — loads the project's members and spec-section
    /// selections, then renders the details view via the view model's <c>From</c>
    /// factory. Both loads are indexed queries against the same request-scoped
    /// DbContext, so they run sequentially — see the same note in
    /// <c>DashboardController.LoadRemindersAsync</c> for why <c>Task.WhenAll</c>
    /// is not used (thread safety).
    /// </summary>
    /// <param name="project">The resolved project from step 1 (non-null).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The project details view.</returns>
    private async Task<IActionResult> RenderDetailsViewAsync(ProjectDetailsDto project, CancellationToken ct)
    {
        var members = await _read.GetMembersAsync(project.ProjectId, ct);
        var specSections = await _specSectionRead.GetForProjectAsync(project.ProjectId, ct);

        return View(ProjectDetailsViewModel.From(project, members, specSections));
    }
}