using System.Linq.Expressions;

namespace AppEngine.EFCore.Repositories;

/// <summary>
/// The allow-list of the orderings of an entity. Only the registered names can be requested; the first one is the default.
/// </summary>
public sealed class SortMap<TEntity> where TEntity : class
{
    private readonly Dictionary<string, Func<IQueryable<TEntity>, bool, IOrderedQueryable<TEntity>>> sorts
        = new(StringComparer.OrdinalIgnoreCase);

    private Func<IQueryable<TEntity>, bool, IOrderedQueryable<TEntity>>? defaultSort;

    /// <summary>
    /// Registers an ordering.
    /// </summary>
    /// <param name="name">The name callers use to request the ordering, compared ignoring case.</param>
    /// <param name="selector">The value to order by.</param>
    /// <returns>This map, to allow chaining.</returns>
    /// <exception cref="ArgumentException">The name is empty or already registered.</exception>
    public SortMap<TEntity> Add<TValue>(string name, Expression<Func<TEntity, TValue>> selector)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(selector);

        IOrderedQueryable<TEntity> Sort(IQueryable<TEntity> query, bool descending)
            => descending ? query.OrderByDescending(selector) : query.OrderBy(selector);

        sorts.Add(name, Sort);
        defaultSort ??= Sort;

        return this;
    }

    // Restituisce null quando non c'è nulla di registrato e non è stato chiesto un nome: decide il repository.
    internal IOrderedQueryable<TEntity>? Apply(IQueryable<TEntity> query, string? sortBy, bool descending)
    {
        if (string.IsNullOrEmpty(sortBy))
        {
            return defaultSort?.Invoke(query, descending);
        }

        // Il messaggio non ripete il valore ricevuto: è un input esterno che finirebbe nei log
        return sorts.TryGetValue(sortBy, out var sort)
            ? sort(query, descending)
            : throw new ArgumentException("The requested ordering is not allowed.", nameof(sortBy));
    }
}
