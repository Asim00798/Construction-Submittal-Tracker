using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Web.Features.Users.Details.ViewModels;

namespace SubmittalTracker.Web.Features.Users.Details;

[Authorize(Policy = "Admin")]
public sealed class UsersDetailsController : Controller
{
    private readonly IUserQueryService _read;

    public UsersDetailsController(
        IUserQueryService read)
    {
        _read = read;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(UserDetailsViewModel.From(dto));
    }
}