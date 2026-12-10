using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.AssignReviewer.ViewModels;

public sealed class SubmittalReassignReviewerViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    [Required(ErrorMessage = "Select a reviewer.")]
    [Display(Name = "New reviewer")]
    public Guid NewReviewerUserId { get; set; }

    [StringLength(500)]
    [Display(Name = "Reason (optional)")]
    public string? Reason { get; set; }

    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? CurrentReviewerName { get; set; }
    public IReadOnlyList<SelectListItem> Candidates { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; set; } = Array.Empty<BreadcrumbItem>();
}