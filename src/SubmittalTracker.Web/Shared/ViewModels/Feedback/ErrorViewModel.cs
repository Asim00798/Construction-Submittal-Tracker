namespace SubmittalTracker.Web.Shared.ViewModels.Feedback;

public sealed class ErrorViewModel
{
    public int StatusCode { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Detail { get; init; }
    public string? CorrelationId { get; init; }
    public bool ShowDetail { get; init; }
}