using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Closure.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Closure;

/// <summary>
/// Submitter-scoped closure actions: acknowledge an Approved-as-Noted decision, or
/// abandon a submittal that is in RevisionRequired instead of resubmitting.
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

    // ── GET: render abandon confirmation ────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Abandon(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal, or short-circuit.
        var (submittal, shortCircuit) = await ResolveAuthorizedSubmittalAsync(
            id, requiredStatus: SubmittalStatus.RevisionRequired, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Render the abandon form.
        return RenderAbandonForm(submittal!);
    }

    // ── POST: abandon submittal ─────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Abandon(Guid id, SubmittalAbandonViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with errors.
        if (await ReRenderAbandonOnInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Persist the abandonment via the Application service.
        await PerformAbandonAsync(id, model.Reason, ct);

        // Step 3 — Confirm and redirect to the submittal's detail page.
        return RedirectToSubmittalDetailsWithSuccess(id, "Submittal abandoned.");
    }

    // ── GET: render acknowledge confirmation ────────────────────────

    [HttpGet]
    public async Task<IActionResult> Acknowledge(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal, or short-circuit.
        var (submittal, shortCircuit) = await ResolveAuthorizedSubmittalAsync(
            id, requiredStatus: SubmittalStatus.AwaitingAcknowledgement, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Render the acknowledge form, showing the reviewer's comments.
        return RenderAcknowledgeForm(submittal!);
    }

    // ── POST: acknowledge submittal ─────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Acknowledge(Guid id, SubmittalAcknowledgeViewModel model, CancellationToken ct)
    {
        // Step 1 — Persist the acknowledgement via the Application service.
        await PerformAcknowledgeAsync(id, model.Comments, ct);

        // Step 2 — Confirm and redirect to the submittal's detail page.
        return RedirectToSubmittalDetailsWithSuccess(id, "Submittal acknowledged and closed.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Shared step 1 for both GET actions — combines submittal existence, project
    /// membership, and required-status checks into one short-circuit. The status
    /// mismatch case redirects to Details (workflow-state mismatch, not 404).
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
    /// Renders the abandon form — simple confirmation with a required reason field.
    /// </summary>
    private IActionResult RenderAbandonForm(SubmittalDetailsDto submittal)
    {
        return View(new SubmittalAbandonViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            Breadcrumbs = BuildSubmittalBreadcrumbs(submittal, "Abandon")
        });
    }

    /// <summary>
    /// Renders the acknowledge form, surfacing the reviewer's comments on the
    /// current revision so the submitter can see what they are acknowledging.
    /// </summary>
    private IActionResult RenderAcknowledgeForm(SubmittalDetailsDto submittal)
    {
        var currentRev = submittal.Revisions.FirstOrDefault(r => r.RevisionId == submittal.CurrentRevisionId);

        return View(new SubmittalAcknowledgeViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            ReviewerComments = currentRev?.Comments,
            Breadcrumbs = BuildSubmittalBreadcrumbs(submittal, "Acknowledge")
        });
    }

    /// <summary>
    /// Step 1 of POST Abandon — re-renders the abandon form with validation errors
    /// when format validation fails.
    /// </summary>
    private async Task<IActionResult?> ReRenderAbandonOnInvalidModelStateAsync(
        Guid id, SubmittalAbandonViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Breadcrumbs = BuildSubmittalBreadcrumbs(dto, "Abandon");
        return View("Abandon", model);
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
    /// Step 2 of POST Abandon — delegates to the Application service, which enforces
    /// <c>EnsureInRole(Submitter)</c>, CROSS-010 membership, the RevisionRequired
    /// state precondition, and a non-empty reason (INV-ST-001).
    /// </summary>
    private Task PerformAbandonAsync(Guid id, string reason, CancellationToken ct)
        => _write.AbandonAsync(id, reason, ct);

    /// <summary>
    /// Step 1 of POST Acknowledge — delegates to the Application service, which
    /// enforces <c>EnsureInRole(Submitter)</c>, CROSS-010 membership, the
    /// AwaitingAcknowledgement state precondition, and the ApprovedAsNoted decision
    /// check (INV-ACK-001).
    /// </summary>
    private Task PerformAcknowledgeAsync(Guid id, string? comments, CancellationToken ct)
        => _write.AcknowledgeAsync(id, comments, ct);

    /// <summary>
    /// Workflow-state-mismatch redirect — target submittal is not in the required
    /// status for this workflow.
    /// <para>
    /// <b>Fixed during refactor:</b> redirect previously targeted <c>"Submittals"</c>
    /// which no longer exists — Track A fix.
    /// </para>
    /// </summary>
    private IActionResult RedirectToSubmittalDetails(Guid id)
        => RedirectToAction("Details", "SubmittalsDetails", new { id });

    /// <summary>
    /// Step 3 of POST Abandon / step 2 of POST Acknowledge — sets the success flash
    /// message and redirects to the submittal's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> same controller-name fix — Track A.
    /// </para>
    /// </summary>
    private IActionResult RedirectToSubmittalDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }
}