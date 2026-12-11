using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Web.Shared.Formatters;

/// <summary>
/// Display-label formatters for submittal-domain enums. Single source of truth
/// used by controllers, view models, and views. Extracted from
/// <c>SubmittalsDetailsController</c> when the list view needed the same labels —
/// moving to a shared formatter rather than duplicating or reaching across
/// controllers.
/// </summary>
public static class SubmittalFormatter
{
    public static string FormatType(SubmittalType type) => type switch
    {
        SubmittalType.ShopDrawing => "Shop Drawing",
        SubmittalType.ProductData => "Product Data",
        SubmittalType.Sample => "Sample",
        SubmittalType.Mockup => "Mockup",
        SubmittalType.OAndM => "O&M Manual",
        SubmittalType.Warranty => "Warranty",
        SubmittalType.Certification => "Certification",
        _ => type.ToString()
    };

    public static string FormatStatus(SubmittalStatus status) => status switch
    {
        SubmittalStatus.Draft => "Draft",
        SubmittalStatus.Submitted => "Submitted",
        SubmittalStatus.UnderReview => "Under Review",
        SubmittalStatus.Approved => "Approved",
        SubmittalStatus.AwaitingAcknowledgement => "Awaiting Acknowledgement",
        SubmittalStatus.Closed => "Closed",
        SubmittalStatus.RevisionRequired => "Revision Required",
        SubmittalStatus.Rejected => "Rejected",
        SubmittalStatus.Withdrawn => "Withdrawn",
        SubmittalStatus.Abandoned => "Abandoned",
        _ => status.ToString()
    };
}