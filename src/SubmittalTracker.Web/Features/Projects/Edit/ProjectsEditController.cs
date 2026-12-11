using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Projects.Edit.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Edit;

public sealed class ProjectsEditController : Controller
{
    private readonly IProjectsService _write;
    private readonly IProjectQueryService _read;
    private readonly ICurrentUserService _currentUser;

    public ProjectsEditController(
        IProjectsService write,
        IProjectQueryService read,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _currentUser = currentUser;
    }

    // ── GET: render edit form ──────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the project, or short-circuit to NotFound.
        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        // Step 2 — Render the edit form populated with the current review period.
        return RenderEditForm(project!);
    }

    // ── POST: persist review period change ─────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, ProjectEditViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form (with the attempted
        // value preserved) so the user can correct and resubmit.
        if (await RejectInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Persist the review period change via the Application service.
        await ChangeReviewPeriodAsync(id, model, ct);

        // Step 3 — Confirm and redirect to the project's detail page.
        return RedirectToProjectDetailsWithSuccess(id);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return null on success (pipeline continues)
    // or a non-null IActionResult on failure (pipeline short-circuits). Decision
    // logic for *why* a step failed lives inside the helper that owns the check.

    /// <summary>
    /// Authorizes the caller and resolves the project for both GET and POST.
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
    /// Renders the edit form from a resolved project, using the project's current
    /// review period as the initial input value.
    /// </summary>
    /// <param name="project">The resolved project (non-null).</param>
    /// <returns>The edit form view.</returns>
    private IActionResult RenderEditForm(ProjectDetailsDto project)
        => View("Edit", BuildEditViewModel(project, attemptedDays: null));

    /// <summary>
    /// Step 1 of POST Edit — when MVC format validation fails, re-renders the edit
    /// form with the user's attempted values preserved (so a typo in the number
    /// field doesn't wipe the rest of the form). Combines three concerns the
    /// original code had scattered:
    /// <list type="number">
    ///   <item>Return null when validation passed (pipeline continues).</item>
    ///   <item>Re-authorize and reload the project on failure (the request is a
    ///   fresh POST — the GET-time resolution is not carried over).</item>
    ///   <item>Re-render the form with the attempted value and any validation
    ///   errors surfaced via ModelState.</item>
    /// </list>
    /// </summary>
    /// <param name="id">The project ID from the route.</param>
    /// <param name="model">The bound form model.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> re-rendering the form with errors, or <c>null</c>
    /// when the model is valid and the pipeline should continue.
    /// </returns>
    private async Task<IActionResult?> RejectInvalidModelStateAsync(
        Guid id,
        ProjectEditViewModel model,
        CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        var (project, notFound) = await ResolveAuthorizedProjectAsync(id, ct);
        if (notFound is { } notFoundResult) return notFoundResult;

        return View("Edit", BuildEditViewModel(project!, attemptedDays: model.DefaultReviewPeriodDays));
    }

    /// <summary>
    /// Builds the edit view model, choosing the review-period value based on
    /// whether this is a fresh render (<paramref name="attemptedDays"/> is null —
    /// use the persisted value) or a post-validation-error re-render (use the
    /// value the user tried to submit, so they can correct it).
    /// </summary>
    /// <param name="project">The resolved project.</param>
    /// <param name="attemptedDays">The attempted value from a failed submit, or null.</param>
    /// <returns>The edit view model.</returns>
    private static ProjectEditViewModel BuildEditViewModel(
        ProjectDetailsDto project,
        int? attemptedDays)
    {
        return new ProjectEditViewModel
        {
            ProjectId = project.ProjectId,
            Number = project.Number,
            Name = project.Name,
            DefaultReviewPeriodDays = attemptedDays ?? project.DefaultReviewPeriodDays
        };
    }

    /// <summary>
    /// Step 2 of POST Edit — delegates the review-period change to the Application
    /// service, which enforces <c>EnsureInRole(ProjectManager)</c>,
    /// <c>EnsureCallerIsProjectMemberAsync</c> (CROSS-010), and the
    /// <c>EnsureActive()</c> guard (archived projects cannot be edited).
    /// </summary>
    /// <param name="id">The project ID from the route.</param>
    /// <param name="model">The validated form model carrying the new period.</param>
    /// <param name="ct">Cancellation token.</param>
    private Task ChangeReviewPeriodAsync(Guid id, ProjectEditViewModel model, CancellationToken ct)
        => _write.ChangeReviewPeriodAsync(id, model.DefaultReviewPeriodDays, ct);

    /// <summary>
    /// Step 3 of POST Edit — sets the success flash message and redirects to the
    /// project's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>ProjectsDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    /// <param name="id">The project ID to redirect to.</param>
    /// <returns>A redirect to <c>ProjectsDetails.Details</c> for the edited project.</returns>
    private IActionResult RedirectToProjectDetailsWithSuccess(Guid id)
    {
        TempData["Success"] = "Review period updated.";
        return RedirectToAction("Details", "ProjectsDetails", new { id });
    }
}