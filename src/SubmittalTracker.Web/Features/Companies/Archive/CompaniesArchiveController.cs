using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Features.Companies.Archive.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Companies.Archive;

[Authorize(Policy = "Admin")]
public sealed class CompaniesArchiveController : Controller
{
    private readonly ICompaniesService _write;
    private readonly ICompanyQueryService _read;

    public CompaniesArchiveController(ICompaniesService write, ICompanyQueryService read)
    {
        _write = write;
        _read = read;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await _write.ArchiveAsync(id, ct);
        TempData["Success"] = "Company archived.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [ActionName("Archive")]
    public async Task<IActionResult> GetArchive(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View(new CompanyArchiveViewModel
        {
            CompanyId = id,
            Name = dto.Name,
            IsArchive = dto.Status == CompanyStatus.Active,
            Breadcrumbs = new[]
            {
            BreadcrumbItem.Link("Companies", "/Companies"),
            BreadcrumbItem.Link(dto.Name, $"/Companies/Details/{id}"),
            BreadcrumbItem.Current(dto.Status == CompanyStatus.Active ? "Archive" : "Reactivate")
        }
        });
    }
}