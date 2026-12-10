using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.RecordDecision.ViewModels;

public sealed class SubmittalRecordDecisionViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    [Required]
    [Display(Name = "Decision")]
    public ReviewDecision Decision { get; set; }

    [StringLength(4000)]
    [Display(Name = "Comments")]
    public string? Comments { get; set; }

    // Display-only properties. `set` (not `init`) because RenderRecordDecisionAsync
    // re-populates them on the same instance after a validation failure.
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int RevisionNumber { get; set; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; set; } = Array.Empty<BreadcrumbItem>();
}