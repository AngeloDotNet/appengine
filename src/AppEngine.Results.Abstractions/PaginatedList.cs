namespace AppEngine.Results;

/// <summary>
/// A page of items.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
public sealed class PaginatedList<T>
{
    /// <summary>
    /// Initializes a new page.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="totalCount">The number of items of all the pages.</param>
    /// <param name="pageNumber">The number of the page, starting from 1.</param>
    /// <param name="pageSize">The maximum number of items of a page.</param>
    /// <exception cref="ArgumentNullException">The items are null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A number is out of range.</exception>
    public PaginatedList(IEnumerable<T> items, int totalCount, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        Items = items;
        TotalCount = totalCount;
        PageNumber = pageNumber;
        PageSize = pageSize;
    }

    /// <summary>The items of the page.</summary>
    public IEnumerable<T> Items { get; }

    /// <summary>The number of items of all the pages.</summary>
    public int TotalCount { get; }

    /// <summary>The number of the page, starting from 1.</summary>
    public int PageNumber { get; }

    /// <summary>The maximum number of items of a page.</summary>
    public int PageSize { get; }

    /// <summary>Whether there is a page after this one.</summary>
    public bool HasNextPage => (long)PageNumber * PageSize < TotalCount;
}
