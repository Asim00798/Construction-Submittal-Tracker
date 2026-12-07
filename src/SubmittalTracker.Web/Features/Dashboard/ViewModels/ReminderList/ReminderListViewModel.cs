namespace SubmittalTracker.Web.Features.Dashboard.ViewModels.ReminderList;

public sealed record ReminderListViewModel
{
    public string Title { get; init; } = string.Empty;
    public string EmptyMessage { get; init; } = string.Empty;
    public IReadOnlyList<ReminderItemViewModel> Items { get; init; } = Array.Empty<ReminderItemViewModel>();
}