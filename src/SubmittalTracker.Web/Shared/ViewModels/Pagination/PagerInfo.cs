namespace SubmittalTracker.Web.Shared.ViewModels.Pagination;

/// <summary>
/// Pagination state for a single pager render. Non-generic so it can be the
/// strongly-typed model of <c>_Pager.cshtml</c> (Razor cannot use <c>dynamic</c>
/// as a view model).
/// </summary>
public sealed class PagerInfo
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}