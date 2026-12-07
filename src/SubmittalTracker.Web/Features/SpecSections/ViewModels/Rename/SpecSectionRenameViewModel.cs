using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Application.SpecSections.Dtos;

namespace SubmittalTracker.Web.Features.SpecSections.ViewModels.Rename;

public sealed class SpecSectionRenameViewModel
{
    [Required]
    public Guid SpecSectionId { get; set; }

    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    public static SpecSectionRenameViewModel From(SpecSectionDetailsDto dto) => new()
    {
        SpecSectionId = dto.SpecSectionId,
        Code = dto.Code,
        Title = dto.Title
    };
}