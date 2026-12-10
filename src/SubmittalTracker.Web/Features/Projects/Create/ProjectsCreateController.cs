using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Web.Features.Projects.Create.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.Controllers;

public sealed class ProjectsCreateController : Controller
{
    private readonly IProjectsService _write;

    public ProjectsCreateController(
        IProjectsService write)
    {
        _write = write;
    }
    
    // ── Create ──────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Create() => View(new ProjectCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "PM")]
    public async Task<IActionResult> Create(ProjectCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _write.CreateProjectAsync(new CreateProjectRequest
        {
            Number = model.Number,
            Name = model.Name,
            DefaultReviewPeriodDays = model.DefaultReviewPeriodDays
        }, ct);

        TempData["Success"] = $"Project '{model.Name}' created.";
        return RedirectToAction(nameof(Details), new { id = result.ProjectId });
    }
}