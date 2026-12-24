namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Represents one page of items together with the paging metadata.
/// </summary>
public class PaginatedList<T>
{
    /// <summary>
    /// Gets or sets the items of the page.
    /// </summary>
    public IEnumerable<T>? Items { get; set; }
    /// <summary>
    /// Gets or sets the zero-based index of the page.
    /// </summary>
    public int PageIndex { get; set; }
    /// <summary>
    /// Gets or sets the number of items in the page.
    /// </summary>
    public int PageSize { get; set; }
    /// <summary>
    /// Gets or sets the total number of items across all pages.
    /// </summary>
    public int TotalCount { get; set; }
    /// <summary>
    /// Gets or sets a value indicating whether another page follows.
    /// </summary>
    public bool HasNextPage { get; set; }

    /// <summary>
    /// Initializes a new, empty instance of the <see cref="PaginatedList{T}"/> class.
    /// </summary>
    public PaginatedList()
    { }

    /// <summary>
    /// Initializes a new instance with the given items.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="hasNextPage">Whether another page follows.</param>
    public PaginatedList(IEnumerable<T>? items, bool hasNextPage = false) : this(items, items?.Count() ?? 0, hasNextPage)
    { }

    /// <summary>
    /// Initializes a new instance with the given items and total count.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    public PaginatedList(IEnumerable<T>? items, int totalCount) : this(items, totalCount, totalCount > items?.Count())
    { }

    /// <summary>
    /// Initializes a new instance with the given items, total count and next page flag.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    /// <param name="hasNextPage">Whether another page follows.</param>
    public PaginatedList(IEnumerable<T>? items, int totalCount, bool hasNextPage) : this(items, totalCount, 0, items?.Count() ?? 0, hasNextPage)
    { }

    /// <summary>
    /// Initializes a new instance with the given items, total count and page index.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    /// <param name="pageIndex">The zero-based index of the page.</param>
    public PaginatedList(IEnumerable<T>? items, int totalCount, int pageIndex) : this(items, totalCount, pageIndex, items?.Count() ?? 0)
    { }

    /// <summary>
    /// Initializes a new instance with the given items, total count, page index and page size.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    /// <param name="pageIndex">The zero-based index of the page.</param>
    /// <param name="pageSize">The number of items in the page.</param>
    public PaginatedList(IEnumerable<T>? items, int totalCount, int pageIndex, int pageSize) : this(items, totalCount, pageIndex, pageSize, totalCount > (pageIndex * pageSize) + (items?.Count() ?? 0))
    { }

    /// <summary>
    /// Initializes a new instance with all the paging metadata.
    /// </summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    /// <param name="pageIndex">The zero-based index of the page.</param>
    /// <param name="pageSize">The number of items in the page.</param>
    /// <param name="hasNextPage">Whether another page follows.</param>
    public PaginatedList(IEnumerable<T>? items, int totalCount, int pageIndex, int pageSize, bool hasNextPage)
    {
        Items = items;
        TotalCount = totalCount;
        PageIndex = pageIndex;
        PageSize = pageSize;
        HasNextPage = hasNextPage;
    }
}