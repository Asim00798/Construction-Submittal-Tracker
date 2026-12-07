using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.ViewModels.Submit;

public sealed class SubmittalSubmitInitialViewModel
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public int DocumentCount { get; init; }
    public int ProjectDefaultReviewPeriodDays { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}