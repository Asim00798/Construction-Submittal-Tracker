namespace SubmittalTracker.Web.Features.Submittals.Details.ViewModels
{
    public sealed class SubmittalAuditItemViewModel
    {
        public Guid TransitionId { get; init; }
        public string FromStatusLabel { get; init; } = string.Empty;
        public string ToStatusLabel { get; init; } = string.Empty;
        public DateTimeOffset ChangedAt { get; init; }
        public string? Reason { get; init; }
    }
}
