using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Web.Features.Dashboard.ViewModels.Index;

namespace SubmittalTracker.Web.Features.Dashboard.Controllers;

public sealed class DashboardController : Controller
{
    private readonly IDashboardQueryService _query;

    public DashboardController(IDashboardQueryService query) => _query = query;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var summary = await _query.GetSummaryAsync(ct);
        var reminders = await _query.GetRemindersAsync(ct);

        return View(DashboardIndexViewModel.Build(summary, reminders));
    }
}