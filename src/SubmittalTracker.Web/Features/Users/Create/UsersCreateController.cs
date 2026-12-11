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
    public IActionResult Create()
        => RenderCreateForm(new UserCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input.
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Create the user via the Application service.
        var result = await CreateUserAsync(model, ct);

        // Step 3 — Confirm and redirect to the new user's detail page.
        return RedirectToUserDetailsWithSuccess(result, model.DisplayName);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Renders the empty create-user form.
    /// </summary>
    private IActionResult RenderCreateForm(UserCreateViewModel model)
        => View(model);

    /// <summary>
    /// Step 1 of POST Create — re-renders the form when format validation fails.
    /// </summary>
    private IActionResult? RejectInvalidModelState(UserCreateViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Step 2 of POST Create — delegates to the Application service, which
    /// enforces <c>EnsureInRole(SystemAdministrator)</c> and provisions both the
    /// Identity user and business User atomically via <c>IUserProvisioningService</c>.
    /// Duplicate email is enforced by the Application service (409) and the DB
    /// unique index (defense in depth).
    /// </summary>
    private Task<CreateUserResult> CreateUserAsync(UserCreateViewModel model, CancellationToken ct)
    {
        return _write.CreateUserAsync(new CreateUserRequest
        {
            Email = model.Email,
            DisplayName = model.DisplayName,
            Role = model.Role,
            InitialPassword = model.InitialPassword
        }, ct);
    }

    /// <summary>
    /// Step 3 of POST Create — sets the success flash message and redirects to the
    /// new user's detail page.
    /// <para>
    /// <b>Fixed during refactor:</b> the redirect previously used
    /// <c>nameof(Details)</c> without a controller name, which fails at runtime
    /// because <c>Details</c> lives on <c>UsersDetailsController</c> (Track A fix).
    /// </para>
    /// </summary>
    private IActionResult RedirectToUserDetailsWithSuccess(
        CreateUserResult result, string displayName)
    {
        TempData["Success"] = $"User '{displayName}' created.";
        return RedirectToAction("Details", "UsersDetails", new { id = result.UserId });
    }
}