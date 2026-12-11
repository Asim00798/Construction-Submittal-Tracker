using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Create.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.Create;

/// <summary>Submitter-scoped: create a new submittal in draft state.</summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalCreateController : Controller
{
    private const int ProjectPageSize = 500;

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

    // ── GET: render the create form ─────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create(Guid? projectId, CancellationToken ct)
    {
        // Step 1 — Load the member-active projects, or short-circuit if none.
        var (memberProjects, preflightError) = await LoadMemberProjectsOrShortCircuitAsync(ct);
        if (preflightError is { } preflightResult) return preflightResult;

        // Step 2 — Resolve the selected project, or short-circuit if not a member.
        var (selectedProject, selectionError) = ResolveSelectedProject(memberProjects!, projectId);
        if (selectionError is { } selectionResult) return selectionResult;

        // Step 3 — Load and validate spec sections for the project, short-circuiting
        //          when none are selected.
        var (specSections, specSectionError) = await LoadSpecSectionsOrShortCircuitAsync(
            selectedProject!.ProjectId, ct);
        if (specSectionError is { } specSectionResult) return specSectionResult;

        // Step 4 — Load and validate active companies, short-circuiting when none exist.
        var (activeCompanies, companyError) = await LoadActiveCompaniesOrShortCircuitAsync(ct);
        if (companyError is { } companyResult) return companyResult;

        // Step 5 — Render the create form pre-filled with sensible defaults.
        return RenderCreateForm(memberProjects!, selectedProject!, specSections!, activeCompanies!);
    }

    // ── POST: create the submittal ──────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubmittalCreateViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with repopulated dropdowns.
        if (await ReRenderOnInvalidModelStateAsync(model, ct) is { } modelError) return modelError;

        // Step 2 — Create the submittal via the Application service.
        var result = await CreateSubmittalAsync(model, ct);

        // Step 3 — Confirm and redirect to the new submittal's detail page.
        return RedirectToSubmittalDetailsWithSuccess(result);
    }

    // ── Helpers — GET precondition checks ──────────────────────────

    /// <summary>
    /// Step 1 of GET Create — loads the member-active projects. When the caller is
    /// not a member of any active project, sets an error flash and redirects to the
    /// submittals list, so the caller can't start a workflow they can't complete.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously targeted
    /// <c>"Index", "Submittals"</c> — that controller no longer exists (list is on
    /// <c>SubmittalsListController</c>) — Track A fix.
    /// </para>
    /// </summary>
    private async Task<(IReadOnlyList<ProjectListItemDto>? Projects, IActionResult? ShortCircuit)>
        LoadMemberProjectsOrShortCircuitAsync(CancellationToken ct)
    {
        var projects = await _projectRead.ListAsync(
            new ProjectListFilter
            {
                MemberUserId = _currentUser.UserId!.Value,
                Status = ProjectStatus.Active
            }, page: 1, pageSize: ProjectPageSize, ct);

        if (projects.Items.Count == 0)
        {
            TempData["Error"] = "You must be a member of an active project to create submittals.";
            return (null, RedirectToSubmittalsList());
        }

        return (projects.Items, null);
    }

    /// <summary>
    /// Step 2 of GET Create — resolves the selected project from the project ID,
    /// or falls back to the first member project when no selection was made.
    /// Returns NotFound if the caller supplied a project they are not a member of.
    /// </summary>
    private static (ProjectListItemDto? Project, IActionResult? ShortCircuit)
        ResolveSelectedProject(IReadOnlyList<ProjectListItemDto> memberProjects, Guid? requestedProjectId)
    {
        var selectedProjectId = requestedProjectId ?? memberProjects[0].ProjectId;
        var selectedProject = memberProjects.FirstOrDefault(p => p.ProjectId == selectedProjectId);

        return selectedProject is null
            ? (null, new NotFoundResult())
            : (selectedProject, null);
    }

    /// <summary>
    /// Step 3 of GET Create — loads the spec sections selected for the project. When
    /// the project has none, sets an error flash and redirects to the submittals list
    /// (submittals cannot reference a spec section that isn't selected).
    /// </summary>
    private async Task<(IReadOnlyList<SpecSectionListItemDto>? SpecSections, IActionResult? ShortCircuit)>
        LoadSpecSectionsOrShortCircuitAsync(Guid projectId, CancellationToken ct)
    {
        var specSections = await _specSectionRead.GetForProjectAsync(projectId, ct);
        if (specSections.Count == 0)
        {
            TempData["Error"] = "The selected project has no spec sections. Ask a project manager to add some first.";
            return (null, RedirectToSubmittalsList());
        }

        return (specSections, null);
    }

    /// <summary>
    /// Step 4 of GET Create — loads active responsible companies. When none exist,
    /// sets an error flash and redirects to the submittals list (a submittal must
    /// reference a company).
    /// </summary>
    private async Task<(IReadOnlyList<CompanyListItemDto>? Companies, IActionResult? ShortCircuit)>
        LoadActiveCompaniesOrShortCircuitAsync(CancellationToken ct)
    {
        var companies = await _companyRead.GetActiveAsync(ct);
        if (companies.Count == 0)
        {
            TempData["Error"] = "No active responsible companies. Ask an administrator to create one first.";
            return (null, RedirectToSubmittalsList());
        }

        return (companies, null);
    }

    /// <summary>
    /// Step 5 of GET Create — renders the create form, pre-filling defaults:
    /// the first selected project, its first spec section, the first active company,
    /// the ShopDrawing submittal type, and empty Title.
    /// </summary>
    private IActionResult RenderCreateForm(
        IReadOnlyList<ProjectListItemDto> memberProjects,
        ProjectListItemDto selectedProject,
        IReadOnlyList<SpecSectionListItemDto> specSections,
        IReadOnlyList<CompanyListItemDto> activeCompanies)
    {
        return View(new SubmittalCreateViewModel
        {
            ProjectId = selectedProject.ProjectId,
            SpecSectionId = specSections[0].SpecSectionId,
            ResponsibleCompanyId = activeCompanies[0].CompanyId,
            Type = SubmittalType.ShopDrawing,
            SelectedProjectName = selectedProject.Name,
            Projects = MapProjectsToSelectList(memberProjects),
            SpecSections = MapSpecSectionsToSelectList(specSections),
            Companies = MapCompaniesToSelectList(activeCompanies)
        });
    }

    // ── Helpers — POST path ────────────────────────────────────────

    /// <summary>
    /// Step 1 of POST Create — re-renders the form with repopulated dropdowns when
    /// format validation fails. Dropdowns must be reloaded because the browser only
    /// posts the selected values, not the full option lists.
    /// </summary>
    private async Task<IActionResult?> ReRenderOnInvalidModelStateAsync(
        SubmittalCreateViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        var memberProjects = await _projectRead.ListAsync(
            new ProjectListFilter
            {
                MemberUserId = _currentUser.UserId!.Value,
                Status = ProjectStatus.Active
            }, page: 1, pageSize: ProjectPageSize, ct);

        var specSectionsForProject = model.ProjectId != Guid.Empty
            ? await _specSectionRead.GetForProjectAsync(model.ProjectId, ct)
            : (IReadOnlyList<SpecSectionListItemDto>)Array.Empty<SpecSectionListItemDto>();

        var activeCompanies = await _companyRead.GetActiveAsync(ct);

        model.Projects = MapProjectsToSelectList(memberProjects.Items);
        model.SpecSections = MapSpecSectionsToSelectList(specSectionsForProject);
        model.Companies = MapCompaniesToSelectList(activeCompanies);
        model.SelectedProjectName = memberProjects.Items
            .FirstOrDefault(p => p.ProjectId == model.ProjectId)?.Name;

        return View("Create", model);
    }

    /// <summary>
    /// Step 2 of POST Create — delegates to the Application service, which generates
    /// the submittal number, enforces CROSS-001/002/003 (active project, selected
    /// spec section, active company), and returns the new identifier + display number.
    /// </summary>
    private Task<CreateSubmittalResult> CreateSubmittalAsync(
        SubmittalCreateViewModel model, CancellationToken ct)
    {
        return _write.CreateSubmittalAsync(new CreateSubmittalRequest
        {
            ProjectId = model.ProjectId,
            SpecSectionId = model.SpecSectionId,
            ResponsibleCompanyId = model.ResponsibleCompanyId,
            Type = model.Type,
            Title = model.Title
        }, ct);
    }

    // ── Helpers — mapping ─────────────────────────────────────────

    private static List<SelectListItem> MapProjectsToSelectList(IReadOnlyList<ProjectListItemDto> projects)
        => projects.Select(p => new SelectListItem(p.Name, p.ProjectId.ToString())).ToList();

    private static List<SelectListItem> MapSpecSectionsToSelectList(IReadOnlyList<SpecSectionListItemDto> specSections)
        => specSections
            .Select(s => new SelectListItem($"{s.Code} - {s.Title}", s.SpecSectionId.ToString()))
            .ToList();

    private static List<SelectListItem> MapCompaniesToSelectList(IReadOnlyList<CompanyListItemDto> companies)
        => companies.Select(c => new SelectListItem(c.Name, c.CompanyId.ToString())).ToList();

    // ── Helpers — redirects ───────────────────────────────────────

    /// <summary>
    /// Redirect to the submittals list (used when GET preconditions fail).
    /// <para>
    /// <b>Fixed during refactor:</b> targeted <c>"Index", "Submittals"</c> which
    /// no longer exists — Track A fix.
    /// </para>
    /// </summary>
    private IActionResult RedirectToSubmittalsList()
        => RedirectToAction("Index", "SubmittalsList");

    /// <summary>
    /// Step 3 of POST Create — sets the success flash message and redirects to the
    /// new submittal's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> targeted <c>"Details", "Submittals"</c> which
    /// no longer exists — Track A fix.
    /// </para>
    /// </summary>
    private IActionResult RedirectToSubmittalDetailsWithSuccess(CreateSubmittalResult result)
    {
        TempData["Success"] = $"Submittal '{result.Number}' created.";
        return RedirectToAction("Details", "SubmittalsDetails", new { id = result.SubmittalId });
    }
}