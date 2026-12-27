namespace AppEngine.EFCore.Options;

/// <summary>
/// Limits applied to paged queries.
/// </summary>
public sealed record PagingOptions
{
    /// <summary>
    /// Gets or sets the page size used when the caller does not specify one.
    /// </summary>
    public int DefaultPageSize { get; set; } = 20;

    /// <summary>
    /// Gets or sets the largest page size a caller can request.
    /// </summary>
    public int MaxPageSize { get; set; } = 100;

    /// <summary>
    /// Determines whether a page request is within the limits.
    /// </summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of items in a page.</param>
    /// <returns><see langword="true"/> if the page can be queried.</returns>
    // Il terzo controllo evita che il calcolo delle righe da saltare vada in overflow.
    public bool IsValid(int pageNumber, int pageSize)
        => pageNumber >= 1 && pageSize >= 1 && pageSize <= MaxPageSize && (long)(pageNumber - 1) * pageSize <= int.MaxValue;
}
