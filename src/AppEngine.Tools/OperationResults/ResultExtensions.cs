namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Provides extension methods to transform the content of a result.
/// </summary>
public static class ResultExtensions
{
    extension<TSource>(Result<TSource> source)
    {
        /// <summary>
        /// Maps the content of a successful result to another type; a failed result keeps its failure information.
        /// </summary>
        /// <param name="mapper">The function that maps the content.</param>
        /// <returns>A result of the destination type.</returns>
        public Result<TDestination> Map<TDestination>(Func<TSource, TDestination> mapper)
        {
            ArgumentNullException.ThrowIfNull(mapper);

            if (source.Success)
            {
                return Result<TDestination>.Ok(mapper(source.Content));
            }

            return new(false, default, source.FailureReason, source.ErrorMessage, source.ErrorDetail, source.Error, source.ValidationErrors);
        }
    }

    extension<TSource>(Result<PaginatedList<TSource>> source)
    {
        /// <summary>
        /// Maps the items of a paginated result to another type, keeping the paging metadata; a failed result keeps its failure information.
        /// </summary>
        /// <param name="mapper">The function that maps each item.</param>
        /// <returns>A paginated result of the destination type.</returns>
        public Result<PaginatedList<TDestination>> MapPaginated<TDestination>(Func<TSource, TDestination> mapper)
        {
            ArgumentNullException.ThrowIfNull(mapper);

            if (source.Success)
            {
                var mappedItems = source.Content.Items?.Select(mapper);
                var mappedList = new PaginatedList<TDestination>(mappedItems, source.Content.TotalCount, source.Content.PageIndex, source.Content.PageSize, source.Content.HasNextPage);

                return Result<PaginatedList<TDestination>>.Ok(mappedList);
            }

            return new(false, default, source.FailureReason, source.ErrorMessage, source.ErrorDetail, source.Error, source.ValidationErrors);
        }
    }
}