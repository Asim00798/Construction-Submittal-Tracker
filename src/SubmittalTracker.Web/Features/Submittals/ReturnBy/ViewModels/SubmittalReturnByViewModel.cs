using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.ReturnBy.ViewModels;

public sealed class SubmittalReturnByViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    [Display(Name = "New Return-By date")]
    [DataType(DataType.Date)]
    public DateOnly? NewDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Reason (optional)")]
    public string? Reason { get; set; }

    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateOnly? CurrentReturnByDate { get; set; }
    public DateOnly? CurrentPlannedReturnByDate { get; set; }
    public bool IsDraft { get; set; }
    public bool IsSubmittedOrUnderReview { get; set; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; set; } = Array.Empty<BreadcrumbItem>();
}