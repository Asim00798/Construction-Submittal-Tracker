using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.RecordDecision.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.RecordDecision;

/// <summary>Reviewer-scoped: recording a decision on the assigned revision.</summary>
[Authorize(Policy = "Reviewer")]
public sealed class SubmittalReviewerRecordDecisionController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalReviewerRecordDecisionController(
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

    [HttpGet]
    public async Task<IActionResult> RecordDecision(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.UnderReview)
            return RedirectToAction("Details", "Submittals", new { id });

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        if (currentRev is null || currentRev.ReviewerUserId != _currentUser.UserId)
        {
            TempData["Error"] = "Only the assigned reviewer can record a decision.";
            return RedirectToAction("Details", "Submittals", new { id });
        }

        return View(new SubmittalRecordDecisionViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            RevisionNumber = currentRev.RevisionNumber,
            Decision = ReviewDecision.Approved,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Record decision")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordDecision(Guid id, SubmittalRecordDecisionViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderRecordDecisionAsync(id, model, ct);

        await _write.RecordDecisionAsync(id, model.Decision, model.Comments, ct);
        TempData["Success"] = "Decision recorded.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    private async Task<IActionResult> RenderRecordDecisionAsync(
        Guid id, SubmittalRecordDecisionViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.RevisionNumber = currentRev?.RevisionNumber ?? 1;
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Record decision")
        };
        return View("RecordDecision", model);
    }
}