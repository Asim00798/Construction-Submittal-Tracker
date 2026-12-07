namespace SubmittalTracker.Web.Features.Dashboard.ViewModels.CountCard;

public sealed record CountCardViewModel
{
    public string Label { get; init; } = string.Empty;
    public int Count { get; init; }
    public string Controller { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public string? StatusFilter { get; init; }
    public bool? Overdue { get; init; }
    public Guid? ReviewerUserId { get; init; }
    public bool? NonTerminalOnly { get; init; }
}