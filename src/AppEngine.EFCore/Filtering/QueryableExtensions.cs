using AppEngine.EFCore.Entities.Interfaces;

namespace AppEngine.EFCore.Filtering;

/// <summary>
/// Provides reusable filters for entity queries.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Keeps only the entities that are not logically deleted.
    /// </summary>
    /// <param name="source">The query to filter.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TEntity> WhereActive<TEntity>(this IQueryable<TEntity> source) where TEntity : class, ISoftDelete
        => source.Where(entity => !entity.IsDeleted);

    /// <summary>
    /// Keeps only the entities of the given tenant. The library does not resolve the current tenant: the caller supplies it.
    /// </summary>
    /// <param name="source">The query to filter.</param>
    /// <param name="tenantId">The tenant identifier, taken from a trusted source and never from unchecked request data.</param>
    /// <returns>The filtered query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tenantId"/> is <see langword="null"/>.</exception>
    public static IQueryable<TEntity> ForTenant<TEntity, TTenantId>(this IQueryable<TEntity> source, TTenantId tenantId)
        where TEntity : class, ITenantEntity<TTenantId>
        where TTenantId : IEquatable<TTenantId>
    {
        // Un tenant nullo non deve diventare "le righe senza tenant"
        ArgumentNullException.ThrowIfNull(tenantId);

        return source.Where(entity => entity.TenantId.Equals(tenantId));
    }
}
