using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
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
    private readonly ICurrentUserService _currentUser;

    public ProjectsSpecSectionsController(
        IProjectsService write,
        IProjectQueryService read,
        ISpecSectionQueryService specSectionRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _specSectionRead = specSectionRead;
        _currentUser = currentUser;
    }

    // ── GET: render spec-sections management page ──────────────────

    [HttpGet]
    public async Task<IActionResult> SpecSections(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the project, or short-circuit to NotFound.
        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Load selected and available spec sections.
        var (selected, available) = await LoadSpecSectionStateAsync(id, ct);

        // Step 3 — Render the spec-sections management view.
        return RenderSpecSectionsView(project!, selected, available);
    }

    // ── POST: select a spec section ─────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectSpecSection(Guid id, Guid specSectionId, CancellationToken ct)
    {
        // Step 1 — Persist the selection via the Application service.
        await PerformSelectAsync(id, specSectionId, ct);

        // Step 2 — Confirm and redirect back to the management page.
        return RedirectToSpecSectionsWithSuccess(id, "Spec section selected.");
    }

    // ── POST: deselect a spec section ───────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeselectSpecSection(Guid id, Guid specSectionId, CancellationToken ct)
    {
        // Step 1 — Persist the deselection via the Application service.
        await PerformDeselectAsync(id, specSectionId, ct);

        // Step 2 — Confirm and redirect back to the management page.
        return RedirectToSpecSectionsWithSuccess(id, "Spec section removed from project.");
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract on GET: helpers return null on success (pipeline
    // continues) or a non-null IActionResult on failure (pipeline short-circuits).
    // POST actions have no branching — they always redirect; business-rule
    // violations (CROSS-005, EnsureActive) propagate from the Application service
    // to GlobalExceptionMiddleware.

    /// <summary>
    /// Authorizes the caller and resolves the project.
    /// <para>
    /// Two checks combined — both result in <see cref="NotFoundResult"/>:
    /// </para>
    /// <list type="bullet">
    ///   <item><b>Membership check</b> — non-members get 404 (data scoping). System
    ///   Administrators bypass per ADR-0005.</item>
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
    private async Task<bool> CanReadProjectAsync(Guid projectId, CancellationToken ct)
    {
        if (_currentUser.Role == UserRole.SystemAdministrator) return true;
        return await _read.IsMemberAsync(projectId, _currentUser.UserId!.Value, ct);
    }

    /// <summary>
    /// Step 2 of GET SpecSections — loads the spec-section state for the project:
    /// <list type="bullet">
    ///   <item><b>Selected</b> — spec sections already chosen for this project
    ///   (via <c>ProjectSpecSection</c> associations).</item>
    ///   <item><b>Available</b> — active spec sections in the tenant catalog
    ///   that are not yet selected for this project. Archived spec sections are
    ///   excluded by <c>GetActiveAsync</c>.</item>
    /// </list>
    /// Both queries run sequentially against the same request-scoped DbContext
    /// (thread safety — see the note in <c>DashboardController.LoadRemindersAsync</c>).
    /// </summary>
    /// <param name="projectId">The project ID whose spec sections to load.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A tuple of (<c>Selected</c>, <c>Available</c>) DTO collections.
    /// </returns>
    private async Task<(
        IReadOnlyList<SpecSectionListItemDto> Selected,
        IReadOnlyList<SpecSectionListItemDto> Available)> LoadSpecSectionStateAsync(
        Guid projectId,
        CancellationToken ct)
    {
        var selected = await _specSectionRead.GetForProjectAsync(projectId, ct);
        var allActive = await _specSectionRead.GetActiveAsync(ct);

        var selectedIds = selected.Select(s => s.SpecSectionId).ToHashSet();
        var available = allActive.Where(s => !selectedIds.Contains(s.SpecSectionId)).ToList();

        return (selected, available);
    }

    /// <summary>
    /// Step 3 of GET SpecSections — renders the management view with selected and
    /// available lists. Both lists are mapped to <see cref="ProjectSpecSectionItemViewModel"/>
    /// via its static <c>From</c> factory (view-model-side mapping keeps the
    /// controller free of formatting).
    /// </summary>
    /// <param name="project">The resolved project (non-null).</param>
    /// <param name="selected">The spec sections currently selected.</param>
    /// <param name="available">The spec sections available to be added.</param>
    /// <returns>The spec-sections management view.</returns>
    private IActionResult RenderSpecSectionsView(
        ProjectDetailsDto project,
        IReadOnlyList<SpecSectionListItemDto> selected,
        IReadOnlyList<SpecSectionListItemDto> available)
    {
        return View(new ProjectSpecSectionsViewModel
        {
            ProjectId = project.ProjectId,
            ProjectName = project.Name,
            SelectedSections = selected.Select(ProjectSpecSectionItemViewModel.From).ToList(),
            AvailableSections = available.Select(ProjectSpecSectionItemViewModel.From).ToList(),
            Breadcrumbs = BuildSpecSectionsBreadcrumbs(project)
        });
    }

    /// <summary>
    /// Builds the breadcrumb trail for the spec-sections management page:
    /// Projects → {project name} → Spec sections.
    /// </summary>
    private static IReadOnlyList<BreadcrumbItem> BuildSpecSectionsBreadcrumbs(ProjectDetailsDto project)
    {
        return new[]
        {
            BreadcrumbItem.Link("Projects", "/Projects"),
            BreadcrumbItem.Link(project.Name, $"/Projects/Details/{project.ProjectId}"),
            BreadcrumbItem.Current("Spec sections")
        };
    }

    /// <summary>
    /// Step 1 of POST SelectSpecSection — delegates to the Application service,
    /// which enforces <c>EnsureInRole(ProjectManager)</c>, CROSS-010 membership,
    /// and the <c>EnsureActive()</c> guard on the project. Empty
    /// <paramref name="specSectionId"/> is rejected by the domain's
    /// <c>ProjectSpecSection</c> constructor (<c>Guard.NotEmpty</c>) and surfaces
    /// as 400 via GlobalExceptionMiddleware.
    /// </summary>
    private Task PerformSelectAsync(Guid projectId, Guid specSectionId, CancellationToken ct)
        => _write.SelectSpecSectionAsync(projectId, specSectionId, ct);

    /// <summary>
    /// Step 1 of POST DeselectSpecSection — delegates to the Application service,
    /// which enforces <c>EnsureInRole(ProjectManager)</c>, CROSS-010 membership,
    /// the <c>EnsureActive()</c> guard, and CROSS-005 (no submittal in the project
    /// references the spec section being removed).
    /// </summary>
    private Task PerformDeselectAsync(Guid projectId, Guid specSectionId, CancellationToken ct)
        => _write.DeselectSpecSectionAsync(projectId, specSectionId, ct);

    /// <summary>
    /// Step 2 of both POST actions — sets the success flash message and redirects
    /// back to the spec-sections management page.
    /// <para>
    /// Self-targeting redirect: <c>nameof(SpecSections)</c> resolves to the
    /// <see cref="SpecSections"/> action on this same controller, so no explicit
    /// controller name is needed (unlike the archive/create/edit controllers where
    /// the target <c>Details</c> lives on a different controller).
    /// </para>
    /// </summary>
    /// <param name="projectId">The project ID to redirect back to.</param>
    /// <param name="successMessage">The flash message shown on the destination page.</param>
    /// <returns>A redirect to <c>ProjectsSpecSections.SpecSections</c> for the project.</returns>
    private IActionResult RedirectToSpecSectionsWithSuccess(Guid projectId, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction(nameof(SpecSections), new { id = projectId });
    }
}