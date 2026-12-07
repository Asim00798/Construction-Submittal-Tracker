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
using SubmittalTracker.Web.Features.Submittals.ViewModels.Abandon;
using SubmittalTracker.Web.Features.Submittals.ViewModels.Acknowledge;
using SubmittalTracker.Web.Features.Submittals.ViewModels.Create;
using SubmittalTracker.Web.Features.Submittals.ViewModels.Document;
using SubmittalTracker.Web.Features.Submittals.ViewModels.Submit;
using SubmittalTracker.Web.Features.Submittals.ViewModels.Withdraw;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.Controllers;

/// <summary>
/// Submitter-scoped actions: drafting, submission, acknowledgement, and voluntary
/// termination. Role enforcement lives in Application services; these actions only
/// gate on submittal state to avoid dispatching clearly-invalid operations.
/// </summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalSubmitterController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ISpecSectionQueryService _specSectionRead;
    private readonly ICompanyQueryService _companyRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalSubmitterController(
        ISubmittalsService write,
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ISpecSectionQueryService specSectionRead,
        ICompanyQueryService companyRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _projectRead = projectRead;
        _specSectionRead = specSectionRead;
        _companyRead = companyRead;
        _currentUser = currentUser;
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

    // ── Draft document management ────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDocument(Guid id, SubmittalDocumentUploadViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid || model.File is null || model.File.Length == 0)
        {
            TempData["Error"] = "Select a file to upload.";
            return RedirectToAction("Details", "Submittals", new { id });
        }

        await using var stream = model.File.OpenReadStream();
        await _write.AddDraftDocumentAsync(
            id, stream, model.File.FileName, model.File.ContentType, model.Description, ct);

        TempData["Success"] = $"File '{model.File.FileName}' uploaded.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDocument(Guid id, Guid documentId, CancellationToken ct)
    {
        await _write.RemoveDraftDocumentAsync(id, documentId, ct);
        TempData["Success"] = "Document removed.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Submit initial ───────────────────────────────────────────────

    [HttpGet]
    [ActionName("SubmitInitial")]
    public async Task<IActionResult> GetSubmitInitial(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.Draft)
            return RedirectToAction("Details", "Submittals", new { id });

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        if (currentRev is null || currentRev.Documents.Count == 0)
        {
            TempData["Error"] = "Upload at least one document before submitting.";
            return RedirectToAction("Details", "Submittals", new { id });
        }

        var project = await _projectRead.GetByIdAsync(dto.ProjectId, ct);

        return View(new SubmittalSubmitInitialViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            DocumentCount = currentRev.Documents.Count,
            ProjectDefaultReviewPeriodDays = project?.DefaultReviewPeriodDays ?? 14,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Submit")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitInitial(Guid id, CancellationToken ct)
    {
        var result = await _write.SubmitInitialRevisionAsync(id, ct);
        TempData["Success"] = $"Revision 1 submitted. Return-By date: {result.ReturnByDate:yyyy-MM-dd}.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Submit revision N+1 ──────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> SubmitRevision(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.RevisionRequired)
            return RedirectToAction("Details", "Submittals", new { id });

        var project = await _projectRead.GetByIdAsync(dto.ProjectId, ct);
        var nextRev = (dto.Revisions.Max(r => (int?)r.RevisionNumber) ?? 0) + 1;

        return View(new SubmittalSubmitRevisionViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            NextRevisionNumber = nextRev,
            ProjectDefaultReviewPeriodDays = project?.DefaultReviewPeriodDays ?? 14,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current($"Submit revision {nextRev}")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitRevision(Guid id, SubmittalSubmitRevisionViewModel model, CancellationToken ct)
    {
        if (model.Files is null || model.Files.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Files), "Select at least one file.");
            return await RenderSubmitRevisionAsync(id, model, ct);
        }

        var uploads = new List<DocumentUpload>(model.Files.Count);
        try
        {
            foreach (var file in model.Files)
            {
                uploads.Add(new DocumentUpload(
                    file.OpenReadStream(),
                    file.FileName,
                    file.ContentType,
                    file.Length,
                    model.Description));
            }

            var result = await _write.SubmitNewRevisionAsync(id, uploads, ct);
            TempData["Success"] = $"Revision {result.RevisionNumber} submitted. Return-By date: {result.ReturnByDate:yyyy-MM-dd}.";
            return RedirectToAction("Details", "Submittals", new { id });
        }
        finally
        {
            foreach (var u in uploads) u.Content.Dispose();
        }
    }

    // ── Acknowledge ──────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Acknowledge(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.AwaitingAcknowledgement)
            return RedirectToAction("Details", "Submittals", new { id });

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);

        return View(new SubmittalAcknowledgeViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            ReviewerComments = currentRev?.Comments,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Acknowledge")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Acknowledge(Guid id, SubmittalAcknowledgeViewModel model, CancellationToken ct)
    {
        await _write.AcknowledgeAsync(id, model.Comments, ct);
        TempData["Success"] = "Submittal acknowledged and closed.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Withdraw / Abandon ───────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.Draft)
            return RedirectToAction("Details", "Submittals", new { id });

        return View(new SubmittalWithdrawViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Withdraw")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(Guid id, SubmittalWithdrawViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderWithdrawAsync(id, model, ct);

        await _write.WithdrawAsync(id, model.Reason, ct);
        TempData["Success"] = "Submittal withdrawn.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Abandon(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.RevisionRequired)
            return RedirectToAction("Details", "Submittals", new { id });

        return View(new SubmittalAbandonViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Abandon")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Abandon(Guid id, SubmittalAbandonViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderAbandonAsync(id, model, ct);

        await _write.AbandonAsync(id, model.Reason, ct);
        TempData["Success"] = "Submittal abandoned.";
        return RedirectToAction("Details", "Submittals", new { id });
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

    private async Task<IActionResult> RenderSubmitRevisionAsync(
        Guid id, SubmittalSubmitRevisionViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var project = await _projectRead.GetByIdAsync(dto.ProjectId, ct);
        var nextRev = (dto.Revisions.Max(r => (int?)r.RevisionNumber) ?? 0) + 1;
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.NextRevisionNumber = nextRev;
        model.ProjectDefaultReviewPeriodDays = project?.DefaultReviewPeriodDays ?? 14;
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current($"Submit revision {nextRev}")
        };
        return View("SubmitRevision", model);
    }

    private async Task<IActionResult> RenderWithdrawAsync(
        Guid id, SubmittalWithdrawViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Withdraw")
        };
        return View("Withdraw", model);
    }

    private async Task<IActionResult> RenderAbandonAsync(
        Guid id, SubmittalAbandonViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Abandon")
        };
        return View("Abandon", model);
    }
}