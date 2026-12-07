using System.ComponentModel.DataAnnotations;

namespace SubmittalTracker.Web.Features.SpecSections.ViewModels.Create;

public sealed class SpecSectionCreateViewModel
{
    [Required]
    [RegularExpression(@"^\d{2} +\d{2} +\d{2}$",
        ErrorMessage = "CSI code must follow the format 'XX XX XX' (e.g., 03 30 00).")]
    [StringLength(8, MinimumLength = 8)]
    [Display(Name = "CSI code")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;
}