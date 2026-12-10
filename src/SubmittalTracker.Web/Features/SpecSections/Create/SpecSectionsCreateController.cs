using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Web.Features.SpecSections.Create.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Create;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsCreateController : Controller
{
    private readonly ISpecSectionsService _write;

    public SpecSectionsCreateController(ISpecSectionsService write)
    {
        _write = write;
    }

    [HttpGet]
    public IActionResult Create() => View(new SpecSectionCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecSectionCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _write.CreateAsync(new CreateSpecSectionRequest
        {
            Code = model.Code,
            Title = model.Title
        }, ct);

        TempData["Success"] = $"Spec section '{model.Code}' created.";
        return RedirectToAction(nameof(Details), new { id = result.SpecSectionId });
    }
}