using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Create.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.Create;

/// <summary>
/// Submitter-scoped actions: drafting, submission, acknowledgement, and voluntary
/// termination. Role enforcement lives in Application services; these actions only
/// gate on submittal state to avoid dispatching clearly-invalid operations.
/// </summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalCreateController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICompanyQueryService _companyRead;

    public SubmittalCreateController(
        ISubmittalsService write,
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ICurrentUserService currentUser,
        ISpecSectionQueryService specSectionRead,
        ICompanyQueryService companyRead)
    {
        _write = write;
        _read = read;
        _projectRead = projectRead;
        _currentUser = currentUser;
        _specSectionRead = specSectionRead;
        _companyRead = companyRead;
    }

    // ── Create ───────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create(Guid? projectId, CancellationToken ct)
    {
        var userId = _currentUser.UserId!.Value;
        var memberProjects = await _projectRead.ListAsync(
            new ProjectListFilter
            {
                MemberUserId = userId,
                Status = Domain.Projects.Enums.ProjectStatus.Active
            }, page: 1, pageSize: 500, ct);

        if (memberProjects.Items.Count == 0)
        {
            TempData["Error"] = "You must be a member of an active project to create submittals.";
            return RedirectToAction("Index", "Submittals");
        }

        var selectedProjectId = projectId ?? memberProjects.Items[0].ProjectId;
        var selectedProject = memberProjects.Items.FirstOrDefault(p => p.ProjectId == selectedProjectId);
        if (selectedProject is null) return NotFound();

        var specSectionsForProject = await _specSectionRead.GetForProjectAsync(selectedProjectId, ct);
        if (specSectionsForProject.Count == 0)
        {
            TempData["Error"] = "The selected project has no spec sections. Ask a project manager to add some first.";
            return RedirectToAction("Index", "Submittals");
        }

        var activeCompanies = await _companyRead.GetActiveAsync(ct);
        if (activeCompanies.Count == 0)
        {
            TempData["Error"] = "No active responsible companies. Ask an administrator to create one first.";
            return RedirectToAction("Index", "Submittals");
        }

        return View(new SubmittalCreateViewModel
        {
            ProjectId = selectedProjectId,
            SpecSectionId = specSectionsForProject[0].SpecSectionId,
            ResponsibleCompanyId = activeCompanies[0].CompanyId,
            Type = SubmittalType.ShopDrawing,
            SelectedProjectName = selectedProject.Name,
            Projects = memberProjects.Items
                .Select(p => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(p.Name, p.ProjectId.ToString()))
                .ToList(),
            SpecSections = specSectionsForProject
                .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(
                    $"{s.Code} - {s.Title}", s.SpecSectionId.ToString()))
                .ToList(),
            Companies = activeCompanies
                .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(c.Name, c.CompanyId.ToString()))
                .ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubmittalCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RepopulateCreateAsync(model, ct);

        var result = await _write.CreateSubmittalAsync(new CreateSubmittalRequest
        {
            ProjectId = model.ProjectId,
            SpecSectionId = model.SpecSectionId,
            ResponsibleCompanyId = model.ResponsibleCompanyId,
            Type = model.Type,
            Title = model.Title
        }, ct);

        TempData["Success"] = $"Submittal '{result.Number}' created.";
        return RedirectToAction("Details", "Submittals", new { id = result.SubmittalId });
    }

    // ── Render helpers ───────────────────────────────────────────────

    private async Task<IActionResult> RepopulateCreateAsync(SubmittalCreateViewModel model, CancellationToken ct)
    {
        var userId = _currentUser.UserId!.Value;
        var memberProjects = await _projectRead.ListAsync(
            new ProjectListFilter
            {
                MemberUserId = userId,
                Status = Domain.Projects.Enums.ProjectStatus.Active
            }, page: 1, pageSize: 500, ct);

        var specSectionsForProject = model.ProjectId != Guid.Empty
            ? await _specSectionRead.GetForProjectAsync(model.ProjectId, ct)
            : Array.Empty<Application.SpecSections.Dtos.SpecSectionListItemDto>();

        var activeCompanies = await _companyRead.GetActiveAsync(ct);

        model.Projects = memberProjects.Items
            .Select(p => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(p.Name, p.ProjectId.ToString()))
            .ToList();
        model.SpecSections = specSectionsForProject
            .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(
                $"{s.Code} - {s.Title}", s.SpecSectionId.ToString()))
            .ToList();
        model.Companies = activeCompanies
            .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(c.Name, c.CompanyId.ToString()))
            .ToList();
        model.SelectedProjectName = memberProjects.Items.FirstOrDefault(p => p.ProjectId == model.ProjectId)?.Name;

        return View("Create", model);
    }
}