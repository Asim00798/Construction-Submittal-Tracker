using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;

namespace SubmittalTracker.Infrastructure.Security.Identity.Services;

/// <summary>
/// Extends the default Identity claim factory to include the custom
/// <c>BusinessRole</c> claim on every issued principal. Required because
/// <c>SignInManager.RefreshSignInAsync</c> and the security-stamp validator
/// rebuild the principal via this factory — not via the explicit
/// <c>SignInWithClaimsAsync</c> call in <c>CookieAuthenticationService.SignInAsync</c>.
/// Without this factory, any cookie re-issuance silently drops the business role,
/// breaking every <c>[Authorize(Policy="...")]</c> check until the user signs in again.
/// </summary>
public sealed class BusinessRoleClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser>
{
    private readonly SubmittalTrackerDbContext _context;

    public BusinessRoleClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        IOptions<IdentityOptions> optionsAccessor,
        SubmittalTrackerDbContext context)
        : base(userManager, optionsAccessor)
    {
        _context = context;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        var businessUser = await _context.BusinessUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == user.Id);

        if (businessUser is not null)
        {
            identity.AddClaim(new Claim(
                CurrentUserService.BusinessRoleClaimType,
                businessUser.Role.ToString()));
        }

        return identity;
    }
}