using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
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
    private const int ReviewerPageSize = 500;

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

    // ── GET: render assign-reviewer form ────────────────────────────

    [HttpGet]
    public async Task<IActionResult> AssignReviewer(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal, or short-circuit.
        var (submittal, shortCircuit) = await ResolveAuthorizedSubmittalAsync(
            id, requiredStatus: SubmittalStatus.Submitted, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Load candidate reviewers.
        var candidates = await LoadReviewerCandidatesAsync(submittal!.ProjectId, ct);

        // Step 3 — Render the assign-reviewer form, pre-filling the prior revision's
        //          reviewer as a suggested default.
        return RenderAssignReviewerForm(submittal, FindPreviousReviewerId(submittal), candidates);
    }

    // ── POST: assign reviewer ──────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignReviewer(Guid id, SubmittalAssignReviewerViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with errors.
        if (await ReRenderOnInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Persist the reviewer assignment via the Application service.
        await PerformAssignAsync(id, model.ReviewerUserId, ct);

        // Step 3 — Confirm and redirect to the submittal's detail page.
        return RedirectToSubmittalDetailsWithSuccess(id, "Reviewer assigned.");
    }

    // ── GET: render reassign-reviewer form ──────────────────────────

    [HttpGet]
    public async Task<IActionResult> ReassignReviewer(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal, or short-circuit.
        var (submittal, shortCircuit) = await ResolveAuthorizedSubmittalAsync(
            id, requiredStatus: SubmittalStatus.UnderReview, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Load the current reviewer's display name and candidate reviewers.
        var currentReviewerName = await LoadCurrentReviewerNameAsync(submittal!, ct);
        var candidates = await LoadReviewerCandidatesAsync(submittal!.ProjectId, ct);

        // Step 3 — Render the reassign-reviewer form.
        return RenderReassignReviewerForm(submittal, currentReviewerName, candidates);
    }

    // ── POST: reassign reviewer ────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReassignReviewer(Guid id, SubmittalReassignReviewerViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with errors.
        if (await ReRenderOnInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Persist the reviewer reassignment via the Application service.
        await PerformReassignAsync(id, model.NewReviewerUserId, model.Reason, ct);

        // Step 3 — Confirm and redirect to the submittal's detail page.
        return RedirectToSubmittalDetailsWithSuccess(id, "Reviewer reassigned.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Shared step 1 for both GET actions — combines three checks into a single
    /// short-circuit: (a) submittal existence, (b) project membership, (c) current
    /// submittal status. Returns either the resolved submittal + null, or null +
    /// an IActionResult to short-circuit with. The status mismatch case redirects
    /// to Details (workflow-state mismatch), not 404.
    /// </summary>
    private async Task<(SubmittalDetailsDto? Submittal, IActionResult? ShortCircuit)>
        ResolveAuthorizedSubmittalAsync(Guid id, SubmittalStatus requiredStatus, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return (null, NotFound());

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return (null, NotFound());

        if (dto.Status != requiredStatus)
            return (null, RedirectToSubmittalDetails(id));

        return (dto, null);
    }

    /// <summary>
    /// Finds the reviewer of the second-most-recent revision, if any. Used to
    /// pre-populate the assign-reviewer form with the prior cycle's reviewer as
    /// a suggested default.
    /// </summary>
    private static Guid? FindPreviousReviewerId(SubmittalDetailsDto submittal)
    {
        return submittal.Revisions
            .OrderByDescending(r => r.RevisionNumber)
            .Skip(1)
            .Select(r => r.ReviewerUserId)
            .FirstOrDefault(r => r.HasValue);
    }

    /// <summary>
    /// Renders the assign-reviewer form, pre-filled with the previous reviewer (or
    /// empty when there is no prior revision) and candidate reviewers.
    /// </summary>
    private IActionResult RenderAssignReviewerForm(
        SubmittalDetailsDto submittal,
        Guid? suggestedReviewerId,
        IReadOnlyList<SelectListItem> candidates)
    {
        return View(new SubmittalAssignReviewerViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            SuggestedReviewerUserId = suggestedReviewerId,
            ReviewerUserId = suggestedReviewerId ?? Guid.Empty,
            Candidates = candidates,
            Breadcrumbs = BuildSubmittalBreadcrumbs(submittal, "Assign reviewer")
        });
    }

    /// <summary>
    /// Step 2 of GET ReassignReviewer — resolves the display name of the currently
    /// assigned reviewer on the current revision, or null when no reviewer is assigned.
    /// </summary>
    private async Task<string?> LoadCurrentReviewerNameAsync(SubmittalDetailsDto submittal, CancellationToken ct)
    {
        var currentRev = submittal.Revisions.FirstOrDefault(r => r.RevisionId == submittal.CurrentRevisionId);
        if (currentRev?.ReviewerUserId is not { } reviewerId) return null;

        var reviewer = await _userRead.GetByIdAsync(reviewerId, ct);
        return reviewer?.DisplayName;
    }

    /// <summary>
    /// Renders the reassign-reviewer form with the current reviewer shown as
    /// context and candidate reviewers available for selection.
    /// </summary>
    private IActionResult RenderReassignReviewerForm(
        SubmittalDetailsDto submittal,
        string? currentReviewerName,
        IReadOnlyList<SelectListItem> candidates)
    {
        return View(new SubmittalReassignReviewerViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            CurrentReviewerName = currentReviewerName,
            Candidates = candidates,
            Breadcrumbs = BuildSubmittalBreadcrumbs(submittal, "Reassign reviewer")
        });
    }

    /// <summary>
    /// Step 1 of both POST actions — re-renders the appropriate form with the posted
    /// model when format validation fails. Each action's model type determines which
    /// render helper is used.
    /// </summary>
    private async Task<IActionResult?> ReRenderOnInvalidModelStateAsync(
        Guid id, object postedModel, CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        return postedModel switch
        {
            SubmittalAssignReviewerViewModel assignModel
                => await RenderAssignReviewerWithErrorsAsync(id, assignModel, ct),
            SubmittalReassignReviewerViewModel reassignModel
                => await RenderReassignReviewerWithErrorsAsync(id, reassignModel, ct),
            _ => throw new InvalidOperationException(
                $"Unexpected model type: {postedModel.GetType().Name}")
        };
    }

    /// <summary>
    /// Re-renders the assign-reviewer form with errors, reloading candidates and
    /// the submittal context on failure.
    /// </summary>
    private async Task<IActionResult> RenderAssignReviewerWithErrorsAsync(
        Guid id, SubmittalAssignReviewerViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Candidates = await LoadReviewerCandidatesAsync(dto.ProjectId, ct);
        model.Breadcrumbs = BuildSubmittalBreadcrumbs(dto, "Assign reviewer");
        return View("AssignReviewer", model);
    }

    /// <summary>
    /// Re-renders the reassign-reviewer form with errors, reloading current reviewer
    /// name, candidates, and the submittal context on failure.
    /// </summary>
    private async Task<IActionResult> RenderReassignReviewerWithErrorsAsync(
        Guid id, SubmittalReassignReviewerViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.CurrentReviewerName = await LoadCurrentReviewerNameAsync(dto, ct);
        model.Candidates = await LoadReviewerCandidatesAsync(dto.ProjectId, ct);
        model.Breadcrumbs = BuildSubmittalBreadcrumbs(dto, "Reassign reviewer");
        return View("ReassignReviewer", model);
    }

    /// <summary>
    /// Loads candidate reviewers — active users with the Technical Reviewer role who
    /// are members of the given project — as select-list items.
    /// <para>
    /// <b>N+1 query:</b> one <c>ListAsync</c> for all active reviewers, then one
    /// <c>IsMemberAsync</c> per reviewer. For hundreds of reviewers this is fine;
    /// if the user base grows, the "active reviewer AND member of project" filter
    /// should move into a single query on <c>IProjectQueryService</c>.
    /// </para>
    /// </summary>
    private async Task<IReadOnlyList<SelectListItem>> LoadReviewerCandidatesAsync(
        Guid projectId, CancellationToken ct)
    {
        var users = await _userRead.ListAsync(
            new UserListFilter { Role = UserRole.TechnicalReviewer, Status = UserStatus.Active },
            page: 1, pageSize: ReviewerPageSize, ct);

        var candidates = new List<SelectListItem>();
        foreach (var user in users.Items)
        {
            if (await _projectRead.IsMemberAsync(projectId, user.UserId, ct))
                candidates.Add(new SelectListItem(
                    $"{user.DisplayName} ({user.Email})",
                    user.UserId.ToString()));
        }
        return candidates;
    }

    /// <summary>
    /// Builds the breadcrumb trail: Submittals → {number} → {current step}.
    /// </summary>
    private static IReadOnlyList<BreadcrumbItem> BuildSubmittalBreadcrumbs(
        SubmittalDetailsDto submittal, string currentStep)
    {
        return new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(submittal.Number, $"/Submittals/Details/{submittal.SubmittalId}"),
            BreadcrumbItem.Current(currentStep)
        };
    }

    /// <summary>
    /// Step 2 of POST AssignReviewer — delegates to the Application service, which
    /// enforces <c>EnsureInRole(ProjectManager)</c>, CROSS-010 membership, and
    /// CROSS-004 (reviewer is TechnicalReviewer + project member).
    /// </summary>
    private Task PerformAssignAsync(Guid id, Guid reviewerUserId, CancellationToken ct)
        => _write.AssignReviewerAsync(id, reviewerUserId, ct);

    /// <summary>
    /// Step 2 of POST ReassignReviewer — delegates to the Application service, which
    /// enforces the same rules as assign plus the "no decision yet" precondition
    /// (INV-RR-002 — cannot reassign after a decision is recorded).
    /// </summary>
    private Task PerformReassignAsync(Guid id, Guid newReviewerUserId, string? reason, CancellationToken ct)
        => _write.ReassignReviewerAsync(id, newReviewerUserId, reason, ct);

    /// <summary>
    /// Workflow-state-mismatch redirect — target submittal is not in the required
    /// status for the requested workflow. Redirects to Details with no error flash
    /// (the button that led here is only shown for valid statuses, so this is the
    /// "someone else changed it" path — an informational return, not an error).
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously targeted
    /// <c>"Submittals"</c>, which no longer exists (Details lives on
    /// <c>SubmittalsDetailsController</c>) — Track A fix.
    /// </para>
    /// </summary>
    private IActionResult RedirectToSubmittalDetails(Guid id)
        => RedirectToAction("Details", "SubmittalsDetails", new { id });

    /// <summary>
    /// Step 3 of both POST actions — sets the success flash message and redirects
    /// to the submittal's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> same controller-name fix as
    /// <see cref="RedirectToSubmittalDetails"/> — Track A fix.
    /// </para>
    /// </summary>
    private IActionResult RedirectToSubmittalDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }
}