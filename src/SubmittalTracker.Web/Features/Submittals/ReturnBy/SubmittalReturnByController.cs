using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.ReturnBy.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.ReturnBy;

/// <summary>ProjectManager-scoped: planned and post-submission Return-By date management.</summary>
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

    // ── GET: render Return-By management form ──────────────────────

    [HttpGet]
    public async Task<IActionResult> ReturnBy(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal + current revision, or short-circuit.
        var (submittal, currentRevision, shortCircuit) = await ResolveAuthorizedSubmittalAsync(id, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Render the Return-By management form.
        return RenderReturnByForm(submittal!, currentRevision);
    }

    // ── POST: set planned Return-By (Draft) ────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPlannedReturnByDate(
        Guid id, SubmittalReturnByViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject missing date and re-render the form with a validation error.
        if (await ReRenderOnMissingDateAsync(id, model, ct) is { } dateError) return dateError;

        // Step 2 — Persist the planned Return-By date via the Application service.
        await _write.SetPlannedReturnByDateAsync(id, model.NewDate!.Value, ct);

        // Step 3 — Confirm and redirect.
        return RedirectToSubmittalDetailsWithSuccess(id, "Planned Return-By date set.");
    }

    // ── POST: override Return-By (Submitted/UnderReview) ───────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OverrideReturnByDate(
        Guid id, SubmittalReturnByViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject missing date and re-render the form with a validation error.
        if (await ReRenderOnMissingDateAsync(id, model, ct) is { } dateError) return dateError;

        // Step 2 — Persist the Return-By override via the Application service.
        await _write.OverrideReturnByDateAsync(id, model.NewDate!.Value, model.Reason, ct);

        // Step 3 — Confirm and redirect.
        return RedirectToSubmittalDetailsWithSuccess(id, "Return-By date overridden.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Shared step 1 for GET and both POSTs — resolves the submittal and its current
    /// revision, enforcing:
    /// <list type="bullet">
    ///   <item>Submittal exists (404).</item>
    ///   <item>Caller is a project member (404 — hide existence).</item>
    ///   <item>Submittal status is Draft, Submitted, or UnderReview (404 — Return-By
    ///   management is only meaningful in these states; other states have no
    ///   editable or pending deadline).</item>
    /// </list>
    /// </summary>
    private async Task<(
        SubmittalDetailsDto? Submittal,
        RevisionSummaryDto? CurrentRevision,
        IActionResult? ShortCircuit)> ResolveAuthorizedSubmittalAsync(
        Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return (null, null, NotFound());

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return (null, null, NotFound());

        if (!IsReturnByEditableStatus(dto.Status))
            return (null, null, NotFound());

        var currentRevision = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        return (dto, currentRevision, null);
    }

    private static bool IsReturnByEditableStatus(SubmittalStatus status)
        => status == SubmittalStatus.Draft
            || status == SubmittalStatus.Submitted
            || status == SubmittalStatus.UnderReview;

    /// <summary>
    /// Step 2 of GET ReturnBy — renders the Return-By management form with the
    /// current Return-By (if submitted) and planned Return-By (if set), plus
    /// status flags that gate which action (set-planned vs. override) the view
    /// exposes.
    /// </summary>
    private IActionResult RenderReturnByForm(SubmittalDetailsDto submittal, RevisionSummaryDto? currentRevision)
    {
        var isDraft = submittal.Status == SubmittalStatus.Draft;
        var isSubmittedOrUnderReview = submittal.Status == SubmittalStatus.Submitted
            || submittal.Status == SubmittalStatus.UnderReview;

        return View(new SubmittalReturnByViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            CurrentReturnByDate = currentRevision?.ReturnByDate,
            CurrentPlannedReturnByDate = currentRevision?.PlannedReturnByDate,
            IsDraft = isDraft,
            IsSubmittedOrUnderReview = isSubmittedOrUnderReview,
            Breadcrumbs = BuildReturnByBreadcrumbs(submittal)
        });
    }

    /// <summary>
    /// Step 1 of both POSTs — re-renders the form when the user did not select a date.
    /// </summary>
    private async Task<IActionResult?> ReRenderOnMissingDateAsync(
        Guid id, SubmittalReturnByViewModel model, CancellationToken ct)
    {
        if (model.NewDate.HasValue) return null;

        ModelState.AddModelError(nameof(model.NewDate), "Select a date.");

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var currentRevision = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        var isDraft = dto.Status == SubmittalStatus.Draft;
        var isSubmittedOrUnderReview = dto.Status == SubmittalStatus.Submitted
            || dto.Status == SubmittalStatus.UnderReview;

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.CurrentReturnByDate = currentRevision?.ReturnByDate;
        model.CurrentPlannedReturnByDate = currentRevision?.PlannedReturnByDate;
        model.IsDraft = isDraft;
        model.IsSubmittedOrUnderReview = isSubmittedOrUnderReview;
        model.Breadcrumbs = BuildReturnByBreadcrumbs(dto);
        return View("ReturnBy", model);
    }

    private static IReadOnlyList<BreadcrumbItem> BuildReturnByBreadcrumbs(SubmittalDetailsDto submittal)
    {
        return new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(submittal.Number, $"/Submittals/Details/{submittal.SubmittalId}"),
            BreadcrumbItem.Current("Return-By date")
        };
    }

    private IActionResult RedirectToSubmittalDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }
}