using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;

namespace SubmittalTracker.Web.Features.Companies.Details;

[Authorize(Policy = "Admin")]
public sealed class CompaniesDetailsController : Controller
{
    private readonly ICompanyQueryService _read;

    public CompaniesDetailsController(ICompanyQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(CompanyDetailsViewModel.From(dto));
    }
}