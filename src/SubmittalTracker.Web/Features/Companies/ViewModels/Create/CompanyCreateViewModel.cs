using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Domain.Companies.Enums;

namespace SubmittalTracker.Web.Features.Companies.ViewModels.Create;

public sealed class CompanyCreateViewModel
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Company name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Company type")]
    public CompanyType Type { get; set; }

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