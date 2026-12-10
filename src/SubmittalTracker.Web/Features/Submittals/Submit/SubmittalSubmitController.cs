using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Submit.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Submit;

/// <summary>
/// Submitter-scoped actions: drafting, submission, acknowledgement, and voluntary
/// termination. Role enforcement lives in Application services; these actions only
/// gate on submittal state to avoid dispatching clearly-invalid operations.
/// </summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalSubmitController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalSubmitController(
        ISubmittalsService write,
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _projectRead = projectRead;
        _currentUser = currentUser;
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
}