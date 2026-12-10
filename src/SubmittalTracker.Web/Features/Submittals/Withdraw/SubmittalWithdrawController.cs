using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Withdraw.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Withdraw;
/// <summary>
/// Submitter-scoped actions: drafting, submission, acknowledgement, and voluntary
/// termination. Role enforcement lives in Application services; these actions only
/// gate on submittal state to avoid dispatching clearly-invalid operations.
/// </summary>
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
    // ── Withdraw ───────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return NotFound();

        if (dto.Status != SubmittalStatus.Draft)
            return RedirectToAction("Details", "Submittals", new { id });

        return View(new SubmittalWithdrawViewModel
        {
            SubmittalId = id,
            Number = dto.Number,
            Title = dto.Title,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Submittals", "/Submittals"),
                BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
                BreadcrumbItem.Current("Withdraw")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(Guid id, SubmittalWithdrawViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderWithdrawAsync(id, model, ct);

        await _write.WithdrawAsync(id, model.Reason, ct);
        TempData["Success"] = "Submittal withdrawn.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Render helpers ───────────────────────────────────────────

    private async Task<IActionResult> RenderWithdrawAsync(
        Guid id, SubmittalWithdrawViewModel model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        model.Number = dto.Number;
        model.Title = dto.Title;
        model.Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(dto.Number, $"/Submittals/Details/{id}"),
            BreadcrumbItem.Current("Withdraw")
        };
        return View("Withdraw", model);
    }
}