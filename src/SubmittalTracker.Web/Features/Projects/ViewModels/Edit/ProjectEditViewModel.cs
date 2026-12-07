using System.ComponentModel.DataAnnotations;

namespace SubmittalTracker.Web.Features.Projects.ViewModels.Edit;

public sealed class ProjectEditViewModel
{
    public Guid ProjectId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;

    [Required]
    [Range(1, 365, ErrorMessage = "Review period must be between 1 and 365 days.")]
    [Display(Name = "Default review period (calendar days)")]
    public int DefaultReviewPeriodDays { get; set; }
}