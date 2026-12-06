namespace SubmittalTracker.Web.Features.Dashboard.ViewModels;

public sealed record ReminderListViewModel
{
    public string Title { get; init; } = string.Empty;
    public string EmptyMessage { get; init; } = string.Empty;
    public IReadOnlyList<ReminderItemViewModel> Items { get; init; } = Array.Empty<ReminderItemViewModel>();
}

public sealed record ReminderItemViewModel
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string StatusLabel { get; init; } = string.Empty;
}