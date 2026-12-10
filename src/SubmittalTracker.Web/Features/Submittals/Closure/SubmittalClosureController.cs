using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Closure.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Closure;

/// <summary>
/// Submitter-scoped actions: drafting, submission, acknowledgement, and voluntary
/// termination. Role enforcement lives in Application services; these actions only
/// gate on submittal state to avoid dispatching clearly-invalid operations.
/// </summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalClosureController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalClosureController(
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


    // ── Abandon ───────────────────────────────────────────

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
}