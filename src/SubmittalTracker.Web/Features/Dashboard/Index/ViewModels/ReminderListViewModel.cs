namespace SubmittalTracker.Web.Features.Dashboard.Index.ViewModels;

public sealed record ReminderListViewModel
{
    public string Title { get; init; } = string.Empty;
    public string EmptyMessage { get; init; } = string.Empty;
    public IReadOnlyList<ReminderItemViewModel> Items { get; init; } = Array.Empty<ReminderItemViewModel>();
}