using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Application.Companies.Dtos;

namespace SubmittalTracker.Web.Features.Companies.Edit.ViewModels;

public sealed class CompanyEditViewModel
{
    [Required]
    public Guid CompanyId { get; set; }

    public string Name { get; set; } = string.Empty;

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

    public static CompanyEditViewModel From(CompanyDetailsDto dto) => new()
    {
        CompanyId = dto.CompanyId,
        Name = dto.Name,
        ContactName = dto.ContactName,
        ContactPhone = dto.ContactPhone,
        ContactEmail = dto.ContactEmail,
        Notes = dto.Notes
    };
}