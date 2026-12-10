using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Web.Features.SpecSections.Rename.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.Rename;

[Authorize(Policy = "PM")]
public sealed class SpecSectionsRenameController : Controller
{
    private readonly ISpecSectionsService _write;
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsRenameController(ISpecSectionsService write, ISpecSectionQueryService read)
    {
        _write = write;
        _read = read;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(SpecSectionRenameViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        await _write.RenameAsync(model.SpecSectionId, model.Title, ct);

        TempData["Success"] = "Spec section renamed.";
        return RedirectToAction(nameof(Details), new { id = model.SpecSectionId });
    }
}