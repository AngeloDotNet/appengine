namespace AppEngine.Results;

/// <summary>
/// Converts the content of a result, keeping its outcome.
/// </summary>
public static class ResultExtensions
{
    extension<TSource>(Result<TSource> result)
    {
        /// <summary>
        /// Converts the content of the result.
        /// </summary>
        /// <typeparam name="TDestination">The type of the new content.</typeparam>
        /// <param name="selector">The conversion; it is not called on a failure or when there is no content.</param>
        /// <returns>A result with the converted content, or with the same failure.</returns>
        public Result<TDestination> Map<TDestination>(Func<TSource, TDestination> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);

            return result.TryGetContent(out var content)
                ? new(selector(content), null)
                : Result<TDestination>.Empty(result.Failure);
        }
    }

    extension<TSource>(Result<PaginatedList<TSource>> result)
    {
        /// <summary>
        /// Converts the items of a paginated result, keeping the pagination.
        /// </summary>
        /// <typeparam name="TDestination">The type of the new items.</typeparam>
        /// <param name="selector">The conversion of an item.</param>
        /// <returns>A result with the converted page, or with the same failure.</returns>
        public Result<PaginatedList<TDestination>> MapPaginated<TDestination>(Func<TSource, TDestination> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);

            return result.Map(page => new PaginatedList<TDestination>([.. page.Items.Select(selector)],
                page.TotalCount, page.PageNumber, page.PageSize));
        }
    }
}
