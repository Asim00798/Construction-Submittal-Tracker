using System.ComponentModel.DataAnnotations;

namespace SubmittalTracker.Web.Features.Projects.Create.ViewModels;

public sealed class ProjectCreateViewModel
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    [Display(Name = "Project number")]
    public string Number { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Project name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(1, 365, ErrorMessage = "Review period must be between 1 and 365 days.")]
    [Display(Name = "Default review period (calendar days)")]
    public int DefaultReviewPeriodDays { get; set; } = 14;
}