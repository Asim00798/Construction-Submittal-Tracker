using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Web.Features.SpecSections.Details.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Details;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsDetailsController : Controller
{
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsDetailsController(ISpecSectionQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(SpecSectionDetailsViewModel.From(dto));
    }
}