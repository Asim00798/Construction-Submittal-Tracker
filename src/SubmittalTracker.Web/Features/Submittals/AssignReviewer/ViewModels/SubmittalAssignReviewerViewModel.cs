using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.AssignReviewer.ViewModels;

public sealed class SubmittalAssignReviewerViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    [Required(ErrorMessage = "Select a reviewer.")]
    [Display(Name = "Reviewer")]
    public Guid ReviewerUserId { get; set; }

    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public Guid? SuggestedReviewerUserId { get; set; }
    public IReadOnlyList<SelectListItem> Candidates { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; set; } = Array.Empty<BreadcrumbItem>();
}