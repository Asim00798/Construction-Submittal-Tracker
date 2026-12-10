namespace SubmittalTracker.Web.Shared.ViewModels.Navigation;

public sealed class BreadcrumbItem
{
    public string Label { get; init; } = string.Empty;
    public string? Url { get; init; }

    public static BreadcrumbItem Link(string label, string url) => new() { Label = label, Url = url };
    public static BreadcrumbItem Current(string label) => new() { Label = label, Url = null };
}