using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Features.SpecSections.Archive.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.SpecSections.Archive;

[Authorize(Policy = "Admin")]
public sealed class SpecSectionsArchiveController : Controller
{
    private readonly ISpecSectionsService _write;
    private readonly ISpecSectionQueryService _read;

    public SpecSectionsArchiveController(ISpecSectionsService write, ISpecSectionQueryService read)
    {
        _write = write;
        _read = read;
    }

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View(new SpecSectionArchiveViewModel
        {
            SpecSectionId = id,
            Code = dto.Code,
            Title = dto.Title,
            IsArchive = dto.Status == SpecSectionStatus.Active,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Spec sections", "/SpecSections"),
                BreadcrumbItem.Link($"{dto.Code} - {dto.Title}", $"/SpecSections/Details/{id}"),
                BreadcrumbItem.Current(dto.Status == SpecSectionStatus.Active ? "Archive" : "Reactivate")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await _write.ArchiveAsync(id, ct);
        TempData["Success"] = "Spec section archived.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _write.ReactivateAsync(id, ct);
        TempData["Success"] = "Spec section reactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}