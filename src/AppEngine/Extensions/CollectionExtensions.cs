using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;

namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for collections, enumerables, queryables and async streams.
/// </summary>
public static class CollectionExtensions
{
    extension<TSource>(IEnumerable<TSource> source)
    {
        /// <summary>
        /// Returns distinct elements of the sequence, comparing them by the key produced by the selector.
        /// </summary>
        /// <param name="keySelector">Function that extracts the comparison key from each element.</param>
        /// <param name="comparer">Optional comparer used to compare the keys.</param>
        /// <returns>The first element found for each distinct key.</returns>
        public IEnumerable<TSource> DistinctBy<TKey>(Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer = null)
            => source.GroupBy(keySelector, comparer).Select(x => x.First());

        /// <summary>
        /// Splits the sequence into consecutive chunks of at most the given size.
        /// </summary>
        /// <param name="chunkSize">Maximum number of elements in each chunk; it must be greater than zero.</param>
        /// <returns>A sequence of arrays, each holding up to <paramref name="chunkSize"/> elements.</returns>
        public IEnumerable<TSource[]> Chunk(int chunkSize)
        {
            if (chunkSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkSize), "Chunk size must be greater than 0");
            }

            return source
                .Select((value, index) => new { Index = index, Value = value })
                .GroupBy(x => x.Index / chunkSize)
                .Select(g => g.Select(x => x.Value).ToArray());
        }

        /// <summary>
        /// Executes an action for every element of the sequence.
        /// </summary>
        /// <param name="action">The action to execute for each element.</param>
        /// <returns>The original sequence, to allow chaining.</returns>
        public IEnumerable<TSource> ForEach(Action<TSource> action)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(action);

            foreach (var item in source)
            {
                action(item);
            }

            return source;
        }

        /// <summary>
        /// Asynchronously executes an action for every element of the sequence, one element at a time.
        /// </summary>
        /// <param name="action">The asynchronous action to execute for each element.</param>
        /// <param name="cancellationToken">Token used to cancel the iteration.</param>
        /// <returns>The original sequence, to allow chaining.</returns>
        public async Task<IEnumerable<TSource>> ForEachAsync(Func<TSource, Task> action, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(action);

            foreach (var item in source)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await action.Invoke(item);
            }

            return source;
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
}