using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SubmittalTracker.Web.Shared.Extensions;

/// <summary>
/// Extension methods for <see cref="ModelStateDictionary"/> that map common
/// framework results (Identity, domain exceptions) into ModelState errors.
/// </summary>
public static class ModelStateExtensions
{
    /// <summary>
    /// Adds every error from an ASP.NET Core Identity <see cref="IdentityResult"/>
    /// to ModelState as a model-level error. Used uniformly across the account and
    /// user-management controllers so the shape of the error surface stays consistent.
    /// </summary>
    public static void AddIdentityErrors(this ModelStateDictionary modelState, IdentityResult result)
    {
        foreach (var error in result.Errors)
            modelState.AddModelError(string.Empty, error.Description);
    }
}