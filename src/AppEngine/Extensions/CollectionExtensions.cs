namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for collections, enumerables, queryables and async streams.
/// </summary>
public static class CollectionExtensions
{
    extension<TSource>(IEnumerable<TSource> source)
    {
        /// <summary>
        /// Executes an action for every element of the sequence.
        /// </summary>
        /// <param name="action">The action to execute for each element.</param>
        /// <returns>The elements the action ran on, to allow chaining: the original collection, or a list when the sequence is deferred.</returns>
        /// <remarks>A deferred sequence is kept in memory entirely: use a plain <c>foreach</c> for very long or endless sequences.</remarks>
        public IEnumerable<TSource> ForEach(Action<TSource> action)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(action);

            if (IsMaterialized(source))
            {
                foreach (var item in source)
                {
                    action(item);
                }

                return source;
            }

            // Una sequenza differita si rieseguirebbe alla lettura successiva, perdendo le modifiche:
            // si restituiscono gli elementi già visti, raccolti uno alla volta
            var items = new List<TSource>();

            foreach (var item in source)
            {
                action(item);
                items.Add(item);
            }

            return items;
        }

        /// <summary>
        /// Asynchronously executes an action for every element of the sequence, one element at a time.
        /// </summary>
        /// <param name="action">The asynchronous action to execute for each element.</param>
        /// <param name="cancellationToken">Token used to cancel the iteration.</param>
        /// <returns>The elements the action ran on, to allow chaining: the original collection, or a list when the sequence is deferred.</returns>
        /// <remarks>A deferred sequence is kept in memory entirely: use a plain <c>foreach</c> for very long or endless sequences.</remarks>
        public async Task<IEnumerable<TSource>> ForEachAsync(Func<TSource, Task> action, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(action);

            var items = IsMaterialized(source) ? null : new List<TSource>();

            foreach (var item in source)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await action.Invoke(item);
                items?.Add(item);
            }

            return items ?? source;
        }

        /// <summary>
        /// Asynchronously projects every element of the sequence, one element at a time.
        /// </summary>
        /// <param name="selector">The asynchronous projection applied to each element.</param>
        /// <param name="cancellationToken">Token used to cancel the iteration.</param>
        /// <returns>The projected elements, in the original order.</returns>
        public async Task<IEnumerable<TResult>> SelectAsync<TResult>(Func<TSource, Task<TResult>> selector, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);

            var result = new List<TResult>();

            foreach (var item in source)
            {
                cancellationToken.ThrowIfCancellationRequested();
                result.Add(await selector(item));
            }

            return result;
        }

        /// <summary>
        /// Determines whether the sequence contains no elements.
        /// </summary>
        /// <returns><see langword="true"/> if the sequence is empty; otherwise <see langword="false"/>.</returns>
        public bool IsEmpty() => !source.Any();

        /// <summary>
        /// Determines whether the sequence contains at least one element.
        /// </summary>
        /// <returns><see langword="true"/> if the sequence has elements; otherwise <see langword="false"/>.</returns>
        public bool IsNotEmpty() => source.Any();

        /// <summary>
        /// Filters the sequence with the predicate only when the condition is true.
        /// </summary>
        /// <param name="condition">Whether the filter must be applied.</param>
        /// <param name="predicate">The filter to apply.</param>
        /// <returns>The filtered sequence when <paramref name="condition"/> is <see langword="true"/>; otherwise the original sequence.</returns>
        public IEnumerable<TSource> WhereIf(bool condition, Func<TSource, bool> predicate)
            => condition ? source.Where(predicate) : source;
    }

    /// <summary>
    /// Returns the sequence, or an empty sequence when it is <see langword="null"/>.
    /// </summary>
    /// <param name="source">The sequence to check.</param>
    /// <returns>The original sequence or an empty one.</returns>
    public static IEnumerable<TSource> EmptyIfNull<TSource>(this IEnumerable<TSource>? source) => source ?? [];

    /// <summary>
    /// Returns the query, or an empty query when it is <see langword="null"/>.
    /// </summary>
    /// <param name="source">The query to check.</param>
    /// <returns>The original query or an empty one.</returns>
    public static IQueryable<TSource> EmptyIfNull<TSource>(this IQueryable<TSource>? source) => source ?? Array.Empty<TSource>().AsQueryable();

    /// <summary>
    /// Asynchronously materializes an async stream into a list.
    /// </summary>
    /// <param name="source">The async stream to read.</param>
    /// <param name="cancellationToken">Token used to cancel the enumeration.</param>
    /// <returns>The elements of the stream, in order.</returns>
    public static async ValueTask<IEnumerable<TSource>> ToListAsync<TSource>(this IAsyncEnumerable<TSource> source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        var list = new List<TSource>();

        await foreach (var item in source.WithCancellation(cancellationToken))
        {
            list.Add(item);
        }

        return list;
    }

    /// <summary>
    /// Removes from the collection every element that matches the predicate.
    /// </summary>
    /// <param name="collection">The collection to modify.</param>
    /// <param name="predicate">Condition that identifies the elements to remove.</param>
    public static void Remove<TSource>(this ICollection<TSource> collection, Func<TSource, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(predicate);

        // RemoveAll è lineare e rimuove proprio gli elementi trovati, anche se uguali ad altri
        if (collection is List<TSource> list)
        {
            list.RemoveAll(element => predicate(element));
            return;
        }

        for (var i = collection.Count - 1; i >= 0; i--)
        {
            var element = collection.ElementAt(i);

            if (predicate(element))
            {
                collection.Remove(element);
            }
        }
    }

    /// <summary>
    /// Determines whether the sequence is <see langword="null"/> or has no elements.
    /// </summary>
    /// <param name="source">The sequence to check.</param>
    /// <returns><see langword="true"/> if the sequence is <see langword="null"/> or empty.</returns>
    public static bool IsNullOrEmpty<TSource>([NotNullWhen(false)] this IEnumerable<TSource>? source) => !source?.Any() ?? true;

    /// <summary>
    /// Determines whether the sequence is not <see langword="null"/> and has at least one element.
    /// </summary>
    /// <param name="source">The sequence to check.</param>
    /// <returns><see langword="true"/> if the sequence has at least one element.</returns>
    public static bool IsNotNullOrEmpty<TSource>([NotNullWhen(true)] this IEnumerable<TSource>? source) => source?.Any() ?? false;

    /// <summary>
    /// Determines whether the sequence is not <see langword="null"/> and has at least one element.
    /// </summary>
    /// <param name="source">The sequence to check.</param>
    /// <returns><see langword="true"/> if the sequence has at least one element.</returns>
    public static bool HasItems<TSource>([NotNullWhen(true)] this IEnumerable<TSource>? source) => source.IsNotNullOrEmpty();

    /// <summary>
    /// Counts the elements of the sequence, optionally only those that match the predicate.
    /// </summary>
    /// <param name="source">The sequence to count; <see langword="null"/> counts as empty.</param>
    /// <param name="predicate">Optional condition the elements must satisfy.</param>
    /// <returns>The number of matching elements, or 0 when the sequence is <see langword="null"/>.</returns>
    public static int GetCount<TSource>(this IEnumerable<TSource>? source, Func<TSource, bool>? predicate = null)
        => (predicate is null ? source?.Count() : source?.Count(predicate)) ?? 0;

    /// <summary>
    /// Counts the elements of the sequence as a <see cref="long"/>, optionally only those that match the predicate.
    /// </summary>
    /// <param name="source">The sequence to count; <see langword="null"/> counts as empty.</param>
    /// <param name="predicate">Optional condition the elements must satisfy.</param>
    /// <returns>The number of matching elements, or 0 when the sequence is <see langword="null"/>.</returns>
    public static long GetLongCount<TSource>(this IEnumerable<TSource>? source, Func<TSource, bool>? predicate = null)
        => (predicate is null ? source?.LongCount() : source?.LongCount(predicate)) ?? 0;

    /// <summary>
    /// Filters the query with the predicate only when the condition is true.
    /// </summary>
    /// <param name="source">The query to filter.</param>
    /// <param name="condition">Whether the filter must be applied.</param>
    /// <param name="predicate">The filter expression to apply.</param>
    /// <returns>The filtered query when <paramref name="condition"/> is <see langword="true"/>; otherwise the original query.</returns>
    public static IQueryable<TSource> WhereIf<TSource>(this IQueryable<TSource> source, bool condition, Expression<Func<TSource, bool>> predicate)
        => condition ? source.Where(predicate) : source;

    private static bool IsMaterialized<TSource>(IEnumerable<TSource> source) => source is ICollection<TSource> or IReadOnlyCollection<TSource>;
}