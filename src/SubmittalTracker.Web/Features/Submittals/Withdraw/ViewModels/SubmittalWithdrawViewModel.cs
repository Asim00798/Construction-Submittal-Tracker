using System.ComponentModel.DataAnnotations;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Withdraw.ViewModels;

public sealed class SubmittalWithdrawViewModel
{
    [Required]
    public Guid SubmittalId { get; set; }

    [Required(ErrorMessage = "A reason is required.")]
    [StringLength(500, MinimumLength = 1)]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;

    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; set; } = Array.Empty<BreadcrumbItem>();
}