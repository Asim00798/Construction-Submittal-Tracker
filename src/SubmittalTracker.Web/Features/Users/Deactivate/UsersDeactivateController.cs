using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Web.Features.Users.Deactivate.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Users.Deactivate;

[Authorize(Policy = "Admin")]
public sealed class UsersDeactivateController : Controller
{
    private readonly IUsersService _write;
    private readonly IUserQueryService _read;

    public UsersDeactivateController(
        IUsersService write,
        IUserQueryService read)
    {
        _write = write;
        _read = read;
    }

    [HttpGet]
    [ActionName("Deactivate")]
    public async Task<IActionResult> GetDeactivate(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        return View(new UserDeactivateViewModel
        {
            UserId = id,
            DisplayName = dto.DisplayName,
            Email = dto.Email,
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Users", "/Users"),
                BreadcrumbItem.Link(dto.DisplayName, $"/Users/Details/{id}"),
                BreadcrumbItem.Current("Deactivate")
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _write.DeactivateAsync(id, ct);
        TempData["Success"] = "User deactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _write.ReactivateAsync(id, ct);
        TempData["Success"] = "User reactivated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}