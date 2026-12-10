using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Web.Features.Users.Create.ViewModels;

namespace SubmittalTracker.Web.Features.Users.Create;

[Authorize(Policy = "Admin")]
public sealed class UsersCreateController : Controller
{
    private readonly IUsersService _write;

    public UsersCreateController(IUsersService write)
    {
        _write = write;
    }
    
    [HttpGet]
    public IActionResult Create() => View(new UserCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _write.CreateUserAsync(new CreateUserRequest
        {
            Email = model.Email,
            DisplayName = model.DisplayName,
            Role = model.Role,
            InitialPassword = model.InitialPassword
        }, ct);

        TempData["Success"] = $"User '{model.DisplayName}' created.";
        return RedirectToAction(nameof(Details), new { id = result.UserId });
    }
}