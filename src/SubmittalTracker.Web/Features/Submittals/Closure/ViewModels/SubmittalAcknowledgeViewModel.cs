using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Closure.ViewModels;

public sealed class SubmittalAcknowledgeViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    [StringLength(2000)]
    [Display(Name = "Acknowledgement note (optional)")]
    public string? Comments { get; set; }

    public string Number { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? ReviewerComments { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}