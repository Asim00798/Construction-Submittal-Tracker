using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Domain.Companies.Enums;

namespace SubmittalTracker.Web.Features.Companies.Create.ViewModels;

public sealed class CompanyCreateViewModel
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Company name")]
    public string Name { get; set; } = string.Empty;

    // Nullable so [Required] actually enforces a selection. A non-nullable enum
    // defaults to GeneralContractor (value 0), silently bypassing the attribute.
    [Required(ErrorMessage = "Select a company type.")]
    [Display(Name = "Company type")]
    public CompanyType? Type { get; set; }

    [StringLength(100)]
    [Display(Name = "Contact name")]
    public string? ContactName { get; set; }

    [StringLength(50)]
    [Display(Name = "Contact phone")]
    public string? ContactPhone { get; set; }

    [EmailAddress]
    [StringLength(254)]
    [Display(Name = "Contact email")]
    public string? ContactEmail { get; set; }

    [StringLength(1000)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }
}