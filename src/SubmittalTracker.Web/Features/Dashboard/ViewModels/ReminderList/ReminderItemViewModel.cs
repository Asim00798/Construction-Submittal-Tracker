namespace SubmittalTracker.Web.Features.Dashboard.ViewModels.ReminderList
{
    public sealed record ReminderItemViewModel
    {
        public Guid SubmittalId { get; init; }
        public string Number { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string StatusLabel { get; init; } = string.Empty;
    }
}
