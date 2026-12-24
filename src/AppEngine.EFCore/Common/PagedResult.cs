namespace AppEngine.EFCore.Common;

/// <summary>
/// Represents one page of a result set together with the paging metadata.
/// </summary>
public sealed class PagedResult<T>
{
    /// <summary>
    /// Gets the items of the current page.
    /// </summary>
    public IList<T> Items { get; init; } = [];
    /// <summary>
    /// Gets the one-based number of the current page.
    /// </summary>
    public int PageNumber { get; init; }
    /// <summary>
    /// Gets the maximum number of items in a page.
    /// </summary>
    public int PageSize { get; init; }
    /// <summary>
    /// Gets the total number of items across all pages.
    /// </summary>
    public int TotalCount { get; init; }
    /// <summary>
    /// Gets the total number of pages, or 0 when the page size is not positive.
    /// </summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    /// <summary>
    /// Gets a value indicating whether a page precedes the current one.
    /// </summary>
    public bool HasPreviousPage => PageNumber > 1;
    /// <summary>
    /// Gets a value indicating whether a page follows the current one.
    /// </summary>
    public bool HasNextPage => PageNumber < TotalPages;
}