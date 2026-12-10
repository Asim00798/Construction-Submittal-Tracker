namespace SubmittalTracker.Web.Shared.ViewModels.Pagination;

public sealed class PagedListViewModel<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    /// <summary>
    /// Non-generic pagination state for <c>_Pager.cshtml</c>. Computed on access;
    /// no state duplication beyond the three init properties.
    /// </summary>
    public PagerInfo Pager => new()
    {
        Page = Page,
        PageSize = PageSize,
        TotalCount = TotalCount
    };
}