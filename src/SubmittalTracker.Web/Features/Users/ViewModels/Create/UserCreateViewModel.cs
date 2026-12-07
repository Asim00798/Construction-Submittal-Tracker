using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Web.Features.Users.ViewModels.Create;

public sealed class UserCreateViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Role")]
    public UserRole Role { get; set; }

    [Required]
    [DataType(DataType.Password)]
    [StringLength(128, MinimumLength = 12, ErrorMessage = "Password must be between 12 and 128 characters.")]
    [Display(Name = "Initial password")]
    public string InitialPassword { get; set; } = string.Empty;
}