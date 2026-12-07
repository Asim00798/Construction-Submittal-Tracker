using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;
using SubmittalTracker.Web.Features.Users.ViewModels.Create;
using SubmittalTracker.Web.Features.Users.ViewModels.Deactivate;
using SubmittalTracker.Web.Features.Users.ViewModels.Details;
using SubmittalTracker.Web.Features.Users.ViewModels.List;
using SubmittalTracker.Web.Features.Users.ViewModels.ResetPassword;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Users.Controllers;

[Authorize(Policy = "Admin")]
public sealed class UsersController : Controller
{
    private readonly IUsersService _write;
    private readonly IUserQueryService _read;
    private readonly IUserSessionManager _sessions;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(
        IUsersService write,
        IUserQueryService read,
        IUserSessionManager sessions,
        UserManager<ApplicationUser> userManager)
    {
        _write = write;
        _read = read;
        _sessions = sessions;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm, UserRole? roleFilter, UserStatus? statusFilter,
        int page = 1, CancellationToken ct = default)
    {
        var filter = new UserListFilter
        {
            SearchTerm = searchTerm,
            Role = roleFilter,
            Status = statusFilter
        };

        var result = await _read.ListAsync(filter, page, pageSize: 20, ct);

        return View(new UserListViewModel
        {
            SearchTerm = searchTerm,
            RoleFilter = roleFilter,
            StatusFilter = statusFilter,
            Pager = new PagedListViewModel<UserListItemViewModel>
            {
                Items = result.Items.Select(UserListItemViewModel.From).ToList(),
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            }
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();
        return View(UserDetailsViewModel.From(dto));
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

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken ct)
        => await RenderResetPasswordAsync(id, null, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        Guid id, UserResetPasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await RenderResetPasswordAsync(id, model, ct);

        var appUser = await _userManager.FindByIdAsync(id.ToString());
        if (appUser is null) return NotFound();

        var token = await _userManager.GeneratePasswordResetTokenAsync(appUser);
        var result = await _userManager.ResetPasswordAsync(appUser, token, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return await RenderResetPasswordAsync(id, model, ct);
        }

        // Rotate the security stamp so any active session fails validation on its
        // next request (within the configured validation interval).
        await _sessions.InvalidateAllAsync(id, ct);

        TempData["Success"] = $"Password reset for '{model.DisplayName}'.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> RenderResetPasswordAsync(
        Guid id, UserResetPasswordViewModel? model, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var vm = model ?? new UserResetPasswordViewModel();
        vm.UserId = dto.UserId;
        vm.DisplayName = dto.DisplayName;
        vm.Email = dto.Email;
        return View("ResetPassword", vm);
    }
}