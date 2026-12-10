namespace SubmittalTracker.Web.Features.Dashboard.Index.ViewModels
{
    public sealed record ReminderItemViewModel
    {
        public Guid SubmittalId { get; init; }
        public string Number { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string StatusLabel { get; init; } = string.Empty;
    }
}
