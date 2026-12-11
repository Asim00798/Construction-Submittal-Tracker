using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.RecordDecision.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.RecordDecision;

/// <summary>Reviewer-scoped: recording a decision on the assigned revision.</summary>
[Authorize(Policy = "Reviewer")]
public sealed class SubmittalRecordDecisionController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalRecordDecisionController(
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

    // ── GET: render decision form ──────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> RecordDecision(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access, resolve submittal, verify UnderReview status
        //          and reviewer assignment, or short-circuit.
        var (submittal, currentRevision, shortCircuit) =
            await ResolveAuthorizedUnderReviewSubmittalAsync(id, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Render the decision form.
        return RenderDecisionForm(submittal!, currentRevision!);
    }

    // ── POST: record decision ──────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordDecision(Guid id, SubmittalRecordDecisionViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with errors.
        if (await ReRenderOnInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Persist the decision via the Application service.
        await PerformRecordDecisionAsync(id, model, ct);

        // Step 3 — Confirm and redirect to the submittal's detail page.
        return RedirectToSubmittalDetailsWithSuccess(id, "Decision recorded.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Shared step 1 for both GET and POST — enforces four preconditions in sequence:
    /// <list type="number">
    ///   <item>Submittal exists (404 otherwise).</item>
    ///   <item>Caller is a project member (404 otherwise — hide existence).</item>
    ///   <item>Submittal status is UnderReview (redirect to Details otherwise —
    ///   workflow-state mismatch, not error).</item>
    ///   <item>Caller is the assigned reviewer on the current revision (error flash +
    ///   redirect to Details — this is an authorization mismatch, shown as a
    ///   message rather than 403 for UX consistency with the prior code).</item>
    /// </list>
    /// </summary>
    private async Task<(
        SubmittalDetailsDto? Submittal,
        RevisionSummaryDto? CurrentRevision,
        IActionResult? ShortCircuit)> ResolveAuthorizedUnderReviewSubmittalAsync(
        Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return (null, null, NotFound());

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return (null, null, NotFound());

        if (dto.Status != SubmittalStatus.UnderReview)
            return (null, null, RedirectToSubmittalDetails(id));

        var currentRevision = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        if (currentRevision is null || currentRevision.ReviewerUserId != _currentUser.UserId)
        {
            return (null, null, RedirectToSubmittalDetailsWithError(
                id, "Only the assigned reviewer can record a decision."));
        }

        return (dto, currentRevision, null);
    }

    /// <summary>
    /// Step 2 of GET RecordDecision — renders the decision form pre-populated with
    /// the default decision (Approved) and current revision number.
    /// </summary>
    private IActionResult RenderDecisionForm(SubmittalDetailsDto submittal, RevisionSummaryDto currentRevision)
    {
        return View(new SubmittalRecordDecisionViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            RevisionNumber = currentRevision.RevisionNumber,
            Decision = ReviewDecision.Approved,
            Breadcrumbs = BuildRecordDecisionBreadcrumbs(submittal)
        });
    }

    /// <summary>
    /// Step 1 of POST RecordDecision — re-renders the decision form with validation
    /// errors when format validation fails.
    /// </summary>
    private async Task<IActionResult?> ReRenderOnInvalidModelStateAsync(
        Guid id, SubmittalRecordDecisionViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var currentRevision = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.RevisionNumber = currentRevision?.RevisionNumber ?? 1;
        model.Breadcrumbs = BuildRecordDecisionBreadcrumbs(dto);
        return View("RecordDecision", model);
    }

    /// <summary>
    /// Builds the breadcrumb trail: Submittals → {number} → Record decision.
    /// </summary>
    private static IReadOnlyList<BreadcrumbItem> BuildRecordDecisionBreadcrumbs(SubmittalDetailsDto submittal)
    {
        return new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(submittal.Number, $"/Submittals/Details/{submittal.SubmittalId}"),
            BreadcrumbItem.Current("Record decision")
        };
    }

    /// <summary>
    /// Step 2 of POST RecordDecision — delegates to the Application service, which
    /// enforces the same reviewer/status/assignment checks again (defense in depth)
    /// plus <c>INV-RV-002</c> (comments required for ReviseAndResubmit / Rejected).
    /// </summary>
    private Task PerformRecordDecisionAsync(Guid id, SubmittalRecordDecisionViewModel model, CancellationToken ct)
        => _write.RecordDecisionAsync(id, model.Decision, model.Comments, ct);

    // ── Helpers — redirects ───────────────────────────────────────

    private IActionResult RedirectToSubmittalDetails(Guid id)
        => RedirectToAction("Details", "SubmittalsDetails", new { id });

    private IActionResult RedirectToSubmittalDetailsWithError(Guid id, string errorMessage)
    {
        TempData["Error"] = errorMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }

    private IActionResult RedirectToSubmittalDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }
}