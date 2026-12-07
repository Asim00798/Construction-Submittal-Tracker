using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Web.Features.Submittals.ViewModels.Create;

public sealed class SubmittalCreateViewModel
{
    [Required]
    public Guid ProjectId { get; set; }

    [Required]
    public Guid SpecSectionId { get; set; }

    [Required]
    public Guid ResponsibleCompanyId { get; set; }

    [Required]
    [Display(Name = "Submittal type")]
    public SubmittalType Type { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    // Display-only
    public string? SelectedProjectName { get; set; }
    public IReadOnlyList<SelectListItem> Projects { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> SpecSections { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Companies { get; set; } = Array.Empty<SelectListItem>();
}