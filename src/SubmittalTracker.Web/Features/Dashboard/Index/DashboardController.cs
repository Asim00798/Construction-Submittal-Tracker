using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Web.Features.Dashboard.Index.ViewModels;

namespace SubmittalTracker.Web.Features.Dashboard.Index;

public sealed class DashboardController : Controller
{
    private readonly IDashboardQueryService _query;

    public DashboardController(IDashboardQueryService query) => _query = query;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // Step 1 — Load the summary counts for the current user's role.
        var summary = await LoadSummaryAsync(ct);

        // Step 2 — Load the reminder lists (overdue, awaiting action, etc.).
        var reminders = await LoadRemindersAsync(ct);

        // Step 3 — Build the role-driven view model and render.
        return RenderDashboard(summary, reminders);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Read action: no short-circuit contract. Both queries are pure reads whose
    // failures propagate to GlobalExceptionMiddleware. Queries run sequentially —
    // see the note on LoadRemindersAsync for why Task.WhenAll is not used.

    /// <summary>
    /// Step 1 of GET Index — loads the role-scoped summary counts from the Application
    /// query service. The service returns role-appropriate counts only (e.g., a
    /// Submitter gets Draft/RevisionRequired/AwaitingAcknowledgement; an Admin gets
    /// system-wide totals), so the controller does not branch on role to decide
    /// which queries to run.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The summary DTO with role-appropriate counts.</returns>
    private Task<DashboardSummaryDto> LoadSummaryAsync(CancellationToken ct)
        => _query.GetSummaryAsync(ct);

    /// <summary>
    /// Step 2 of GET Index — loads the reminder lists from the Application query
    /// service. Returns role-appropriate lists (a Reviewer gets "AssignedToMe" and
    /// "OverdueAssignedToMe"; a PM gets "AwaitingReviewerAssignment" and
    /// "OverdueInMyProjects"; etc.).
    /// <para>
    /// <b>Why this is not parallelized with step 1:</b> both queries execute against
    /// the same request-scoped <c>DbContext</c>, which is not thread-safe. Running
    /// them via <c>Task.WhenAll</c> would throw
    /// <c>InvalidOperationException: A second operation was started on this context
    /// before a previous operation completed</c>. Parallelization would require
    /// separate DbContexts (a different service or a parallel-query feature in the
    /// query contract), and the cost of two sequential queries per dashboard load
    /// is negligible — both are indexed, bounded aggregations.
    /// </para>
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The reminder DTOs with role-appropriate lists.</returns>
    private Task<RemindersDto> LoadRemindersAsync(CancellationToken ct)
        => _query.GetRemindersAsync(ct);

    /// <summary>
    /// Step 3 of GET Index — maps the Application DTOs into the dashboard view model
    /// via the static <c>Build</c> factory and returns the view. All role branching,
    /// count labeling, and reminder list shaping happens inside the view model — the
    /// controller does not gate rendering on the current role.
    /// </summary>
    /// <param name="summary">The summary DTO from step 1.</param>
    /// <param name="reminders">The reminders DTO from step 2.</param>
    /// <returns>The dashboard view.</returns>
    private IActionResult RenderDashboard(DashboardSummaryDto summary, RemindersDto reminders)
        => View(DashboardIndexViewModel.Build(summary, reminders));
}