using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Web.Features.Projects.Create.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Create;

public sealed class ProjectsCreateController : Controller
{
    private readonly IProjectsService _write;

    public ProjectsCreateController(IProjectsService write)
    {
        _write = write;
    }

    // ── GET: render empty create form ───────────────────────────────

    [HttpGet]
    public IActionResult Create()
        => RenderCreateForm(new ProjectCreateViewModel());

    // ── POST: create a new project ──────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "PM")]
    public async Task<IActionResult> Create(ProjectCreateViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Create the project via the Application service.
        var result = await CreateProjectAsync(model, ct);

        // Step 3 — Confirm and redirect to the new project's detail page.
        return RedirectToProjectDetailsWithSuccess(result, model.Name);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract on POST: helpers return null on success (pipeline
    // continues) or a non-null IActionResult on failure. Decision logic for *why*
    // a step failed lives inside the helper that owns the check.

    /// <summary>
    /// Renders the empty create form. Single named entry point so any future
    /// default-population logic (e.g., a default review period from config) has
    /// one place to live.
    /// </summary>
    /// <param name="model">The view model to render with (typically empty).</param>
    /// <returns>The create form view.</returns>
    private IActionResult RenderCreateForm(ProjectCreateViewModel model)
        => View(model);

    /// <summary>
    /// Step 1 of POST Create — re-renders the form with the current model when
    /// MVC's format validation (DataAnnotations on <see cref="ProjectCreateViewModel"/>)
    /// fails.
    /// </summary>
    /// <param name="model">The bound form model.</param>
    /// <returns>
    /// A <see cref="ViewResult"/> re-rendering the form with validation errors, or
    /// <c>null</c> when the model is valid and the pipeline should continue.
    /// </returns>
    private IActionResult? RejectInvalidModelState(ProjectCreateViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Create — delegates to the Application service to create the
    /// project. The service enforces <c>EnsureInRole(ProjectManager)</c> and returns
    /// the new project's identifier.
    /// </summary>
    /// <param name="model">The validated form model.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The creation result carrying the new project's ID.</returns>
    private Task<CreateProjectResult> CreateProjectAsync(
        ProjectCreateViewModel model,
        CancellationToken ct)
    {
        return _write.CreateProjectAsync(new CreateProjectRequest
        {
            Number = model.Number,
            Name = model.Name,
            DefaultReviewPeriodDays = model.DefaultReviewPeriodDays
        }, ct);
    }

    /// <summary>
    /// Step 3 of POST Create — sets the success flash message and redirects to the
    /// new project's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>ProjectsDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    /// <param name="result">The creation result carrying the new project ID.</param>
    /// <param name="projectName">The project name, for the success flash message.</param>
    /// <returns>A redirect to <c>ProjectsDetails.Details</c> for the new project.</returns>
    private IActionResult RedirectToProjectDetailsWithSuccess(
        CreateProjectResult result,
        string projectName)
    {
        TempData["Success"] = $"Project '{projectName}' created.";
        return RedirectToAction("Details", "ProjectsDetails", new { id = result.ProjectId });
    }
}