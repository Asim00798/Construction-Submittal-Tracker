using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Withdraw.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Withdraw;

/// <summary>Submitter-scoped: withdraw a Draft submittal before first submission.</summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalWithdrawController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalWithdrawController(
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

    // ── GET: render withdraw confirmation ──────────────────────────

    [HttpGet]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal in Draft status, or short-circuit.
        var (submittal, shortCircuit) = await ResolveAuthorizedDraftAsync(id, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Render the withdraw confirmation form.
        return RenderWithdrawForm(submittal!);
    }

    // ── POST: withdraw submittal ──────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(Guid id, SubmittalWithdrawViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input and re-render the form with errors.
        if (await ReRenderOnInvalidModelStateAsync(id, model, ct) is { } modelError) return modelError;

        // Step 2 — Persist the withdrawal via the Application service.
        await PerformWithdrawAsync(id, model.Reason, ct);

        // Step 3 — Confirm and redirect.
        return RedirectToSubmittalDetailsWithSuccess(id, "Submittal withdrawn.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Step 1 of GET Withdraw — resolves the submittal in Draft status, enforcing
    /// membership, existence, and status. Status mismatch redirects to Details
    /// (workflow-state mismatch, not 404).
    /// </summary>
    private async Task<(SubmittalDetailsDto? Submittal, IActionResult? ShortCircuit)>
        ResolveAuthorizedDraftAsync(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return (null, NotFound());

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return (null, NotFound());

        if (dto.Status != SubmittalStatus.Draft)
            return (null, RedirectToSubmittalDetails(id));

        return (dto, null);
    }

    /// <summary>
    /// Step 2 of GET Withdraw — renders the withdraw confirmation form.
    /// </summary>
    private IActionResult RenderWithdrawForm(SubmittalDetailsDto submittal)
    {
        return View(new SubmittalWithdrawViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            Breadcrumbs = BuildWithdrawBreadcrumbs(submittal)
        });
    }

    /// <summary>
    /// Step 1 of POST Withdraw — re-renders the form with validation errors when
    /// the user submitted an invalid reason (empty, too long, etc.).
    /// </summary>
    private async Task<IActionResult?> ReRenderOnInvalidModelStateAsync(
        Guid id, SubmittalWithdrawViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid) return null;

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Breadcrumbs = BuildWithdrawBreadcrumbs(dto);
        return View("Withdraw", model);
    }

    private static IReadOnlyList<BreadcrumbItem> BuildWithdrawBreadcrumbs(SubmittalDetailsDto submittal)
    {
        return new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(submittal.Number, $"/Submittals/Details/{submittal.SubmittalId}"),
            BreadcrumbItem.Current("Withdraw")
        };
    }

    /// <summary>
    /// Step 2 of POST Withdraw — delegates to the Application service, which enforces
    /// <c>EnsureInRole(Submitter)</c>, CROSS-010 membership, the Draft status
    /// precondition, and a non-empty reason (INV-ST-001).
    /// </summary>
    private Task PerformWithdrawAsync(Guid id, string reason, CancellationToken ct)
        => _write.WithdrawAsync(id, reason, ct);

    private IActionResult RedirectToSubmittalDetails(Guid id)
        => RedirectToAction("Details", "SubmittalsDetails", new { id });

    private IActionResult RedirectToSubmittalDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }
}