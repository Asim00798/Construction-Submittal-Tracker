using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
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
        // Step 1 — Authorize access and resolve the project, or short-circuit to NotFound.
        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the archive/reactivate confirmation view.
        return RenderArchiveConfirmation(project!);
    }

    // ── POST: archive ───────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the archive.
        await PerformArchiveAsync(id, ct);

        // Step 2 — Confirm and redirect to the project's detail page.
        return RedirectToProjectDetailsWithSuccess(id, "Project archived.");
    }

    // ── POST: reactivate ────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        // Step 1 — Perform the reactivate.
        await PerformReactivateAsync(id, ct);

        // Step 2 — Confirm and redirect to the project's detail page.
        return RedirectToProjectDetailsWithSuccess(id, "Project reactivated.");
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // GET has a short-circuit contract: helpers return null on success (pipeline
    // continues) or a non-null IActionResult on failure. POST actions have no
    // branching — they always redirect; failures propagate from the Application
    // service to GlobalExceptionMiddleware.

    /// <summary>
    /// Step 1 of GET Archive — authorizes the caller and resolves the project.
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
    /// membership; all other roles must be project members. Returns false when
    /// the caller cannot read the project — the caller renders this as 404 to
    /// avoid leaking project existence.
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
    /// Step 2 of GET Archive — renders the archive/reactivate confirmation view.
    /// The view model's <c>IsArchive</c> flag drives whether the confirmation reads
    /// "Archive" (project currently Active) or "Reactivate" (project currently Archived).
    /// </summary>
    /// <param name="project">The resolved project from step 1 (non-null).</param>
    /// <returns>The archive confirmation view.</returns>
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

    /// <summary>
    /// Builds the breadcrumb trail for the archive confirmation page:
    /// Projects → {project name} → Archive/Reactivate.
    /// </summary>
    /// <param name="project">The project being archived or reactivated.</param>
    /// <param name="isArchive">True for Archive, false for Reactivate.</param>
    /// <returns>The ordered breadcrumb items.</returns>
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

    /// <summary>
    /// Step 1 of POST Archive — delegates the archive mutation to the Application
    /// service, which enforces <c>EnsureInRole(ProjectManager)</c> and
    /// <c>EnsureCallerIsProjectMemberAsync</c> (CROSS-010), plus CROSS-009
    /// (no non-terminal submittals block archiving).
    /// </summary>
    /// <param name="id">The project ID to archive.</param>
    /// <param name="ct">Cancellation token.</param>
    private Task PerformArchiveAsync(Guid id, CancellationToken ct)
        => _write.ArchiveAsync(id, ct);

    /// <summary>
    /// Step 1 of POST Reactivate — delegates the reactivate mutation to the
    /// Application service. Same authorization and business-rule enforcement as
    /// <see cref="PerformArchiveAsync"/> (without the non-terminal submittals check,
    /// which only applies to archiving).
    /// </summary>
    /// <param name="id">The project ID to reactivate.</param>
    /// <param name="ct">Cancellation token.</param>
    private Task PerformReactivateAsync(Guid id, CancellationToken ct)
        => _write.ReactivateAsync(id, ct);

    /// <summary>
    /// Step 2 of POST Archive/Reactivate — sets the success flash message and
    /// redirects to the project's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>ProjectsDetailsController</c>, not this
    /// archive controller (Track A fix).
    /// </para>
    /// </summary>
    /// <param name="id">The project ID to redirect to.</param>
    /// <param name="successMessage">The flash message shown on the destination page.</param>
    /// <returns>A redirect to <c>ProjectsDetails.Details</c> for the affected project.</returns>
    private IActionResult RedirectToProjectDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "ProjectsDetails", new { id });
    }
}