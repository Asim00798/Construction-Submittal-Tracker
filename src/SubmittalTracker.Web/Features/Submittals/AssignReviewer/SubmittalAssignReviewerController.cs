using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.AssignReviewer.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.AssignReviewer;

/// <summary>ProjectManager-scoped: reviewer assignment and Return-By deadline management.</summary>
[Authorize(Policy = "PM")]
public sealed class SubmittalAssignReviewerController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly IUserQueryService _userRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalAssignReviewerController(
        ISubmittalsService write,
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        IUserQueryService userRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _projectRead = projectRead;
        _userRead = userRead;
        _currentUser = currentUser;
    }

    // ── Assign reviewer ──────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> AssignReviewer(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.Submitted)
            return RedirectToAction("Details", "Submittals", new { id });

        var candidates = await LoadReviewerCandidatesAsync(dto.ProjectId, ct);

        var previousReviewerId = dto.Revisions
            .OrderByDescending(r => r.RevisionNumber)
            .Skip(1)
            .Select(r => r.ReviewerUserId)
            .FirstOrDefault(r => r.HasValue);

        return View(new SubmittalAssignReviewerViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            SuggestedReviewerUserId = previousReviewerId,
            ReviewerUserId = previousReviewerId ?? Guid.Empty,
            Candidates = candidates,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Assign reviewer")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignReviewer(Guid id, SubmittalAssignReviewerViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderAssignReviewerAsync(id, model, ct);

        await _write.AssignReviewerAsync(id, model.ReviewerUserId, ct);
        TempData["Success"] = "Reviewer assigned.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Reassign reviewer ────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ReassignReviewer(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.UnderReview)
            return RedirectToAction("Details", "Submittals", new { id });

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        var currentReviewerName = currentRev?.ReviewerUserId.HasValue == true
            ? (await _userRead.GetByIdAsync(currentRev.ReviewerUserId!.Value, ct))?.DisplayName
            : null;

        var candidates = await LoadReviewerCandidatesAsync(dto.ProjectId, ct);

        return View(new SubmittalReassignReviewerViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            CurrentReviewerName = currentReviewerName,
            Candidates = candidates,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Reassign reviewer")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReassignReviewer(Guid id, SubmittalReassignReviewerViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderReassignReviewerAsync(id, model, ct);

        await _write.ReassignReviewerAsync(id, model.NewReviewerUserId, model.Reason, ct);
        TempData["Success"] = "Reviewer reassigned.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Render helpers ───────────────────────────────────────────────

    private async Task<IActionResult> RenderAssignReviewerAsync(
        Guid id, SubmittalAssignReviewerViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Candidates = await LoadReviewerCandidatesAsync(dto.ProjectId, ct);
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Assign reviewer")
        };
        return View("AssignReviewer", model);
    }

    private async Task<IActionResult> RenderReassignReviewerAsync(
        Guid id, SubmittalReassignReviewerViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var currentRev = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.CurrentReviewerName = currentRev?.ReviewerUserId.HasValue == true
            ? (await _userRead.GetByIdAsync(currentRev.ReviewerUserId!.Value, ct))?.DisplayName
            : null;
        model.Candidates = await LoadReviewerCandidatesAsync(dto.ProjectId, ct);
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Reassign reviewer")
        };
        return View("ReassignReviewer", model);
    }

    // ── Data loaders ─────────────────────────────────────────────────

    private async Task<List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>> LoadReviewerCandidatesAsync(
        Guid projectId, CancellationToken ct)
    {
        var users = await _userRead.ListAsync(
            new UserListFilter
            {
                Role = UserRole.TechnicalReviewer,
                Status = UserStatus.Active
            }, page: 1, pageSize: 500, ct);

        var result = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
        foreach (var u in users.Items)
        {
            if (await _projectRead.IsMemberAsync(projectId, u.UserId, ct))
                result.Add(new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(
                    $"{u.DisplayName} ({u.Email})", u.UserId.ToString()));
        }
        return result;
    }
}