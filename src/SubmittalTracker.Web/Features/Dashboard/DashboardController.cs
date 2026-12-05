using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Web.Features.Dashboard.ViewModels;

namespace SubmittalTracker.Web.Features.Dashboard;

public sealed class DashboardController : Controller
{
    private readonly IDashboardQueryService _query;

    public DashboardController(IDashboardQueryService query) => _query = query;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        DashboardSummaryDto summary = await _query.GetSummaryAsync(ct);
        return View(DashboardIndexViewModel.From(summary));
    }
}