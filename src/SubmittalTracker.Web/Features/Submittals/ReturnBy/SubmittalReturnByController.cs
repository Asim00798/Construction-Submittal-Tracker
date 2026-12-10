using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.ReturnBy.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.ReturnBy;

/// <summary>ProjectManager-scoped: reviewer assignment and Return-By deadline management.</summary>
[Authorize(Policy = "PM")]
public sealed class SubmittalReturnByController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalReturnByController(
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

    // ── Return-By management ─────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ReturnBy(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        var isDraft = dto.Status == SubmittalStatus.Draft;
        var isSubmittedOrUnderReview =
            dto.Status == SubmittalStatus.Submitted || dto.Status == SubmittalStatus.UnderReview;
        if (!isDraft && !isSubmittedOrUnderReview) return NotFound();

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);

        return View(new SubmittalReturnByViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            CurrentReturnByDate = currentRev?.ReturnByDate,
            CurrentPlannedReturnByDate = currentRev?.PlannedReturnByDate,
            IsDraft = isDraft,
            IsSubmittedOrUnderReview = isSubmittedOrUnderReview,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Return-By date")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPlannedReturnByDate(
        Guid id, SubmittalReturnByViewModel model, CancellationToken ct)
    {
        if (!model.NewDate.HasValue)
        {
            ModelState.AddModelError(nameof(model.NewDate), "Select a date.");
            return await RenderReturnByAsync(id, model, ct);
        }

        await _write.SetPlannedReturnByDateAsync(id, model.NewDate.Value, ct);
        TempData["Success"] = "Planned Return-By date set.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OverrideReturnByDate(
        Guid id, SubmittalReturnByViewModel model, CancellationToken ct)
    {
        if (!model.NewDate.HasValue)
        {
            ModelState.AddModelError(nameof(model.NewDate), "Select a date.");
            return await RenderReturnByAsync(id, model, ct);
        }

        await _write.OverrideReturnByDateAsync(id, model.NewDate.Value, model.Reason, ct);
        TempData["Success"] = "Return-By date overridden.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Render helpers ───────────────────────────────────────────────

    private async Task<IActionResult> RenderReturnByAsync(
        Guid id, SubmittalReturnByViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        var isDraft = dto.Status == SubmittalStatus.Draft;
        var isSubmittedOrUnderReview =
            dto.Status == SubmittalStatus.Submitted || dto.Status == SubmittalStatus.UnderReview;

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.CurrentReturnByDate = currentRev?.ReturnByDate;
        model.CurrentPlannedReturnByDate = currentRev?.PlannedReturnByDate;
        model.IsDraft = isDraft;
        model.IsSubmittedOrUnderReview = isSubmittedOrUnderReview;
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Return-By date")
        };
        return View("ReturnBy", model);
    }
}