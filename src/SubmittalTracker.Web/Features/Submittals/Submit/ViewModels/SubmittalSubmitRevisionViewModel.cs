using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Submit.ViewModels;

public sealed class SubmittalSubmitRevisionViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int NextRevisionNumber { get; set; }
    public int ProjectDefaultReviewPeriodDays { get; set; }

    [Required(ErrorMessage = "Select at least one file.")]
    [MinLength(1, ErrorMessage = "Select at least one file.")]
    [Display(Name = "Files")]
    public List<IFormFile> Files { get; set; } = new();

    [StringLength(500)]
    [Display(Name = "Description (optional)")]
    public string? Description { get; set; }

    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; set; } = Array.Empty<BreadcrumbItem>();
}