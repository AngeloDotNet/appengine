using OperationResults;

namespace AppEngine.EFCore.Repositories.Interfaces;

/// <summary>
/// Defines generic data access operations for an entity. No operation saves: the caller saves the database context.
/// </summary>
public interface IRepository<TEntity, TKey> where TEntity : class
{
    /// <summary>
    /// Gets an entity by its identifier.
    /// </summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The entity, or <see langword="null"/> when it is not found.</returns>
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all the entities, without change tracking.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The list of entities.</returns>
    Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one page of entities, ordered and without change tracking.
    /// </summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of items in a page, up to the configured maximum.</param>
    /// <param name="sortBy">A name registered in the sort allow-list, or <see langword="null"/> for the default ordering.</param>
    /// <param name="descending">Whether to reverse the ordering.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The requested page with its paging metadata; <c>PageIndex</c> is zero-based.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The page number or size is outside the limits.</exception>
    /// <exception cref="ArgumentException"><paramref name="sortBy"/> is not in the allow-list.</exception>
    Task<PaginatedList<TEntity>> GetPagedAsync(int pageNumber, int pageSize, string? sortBy = null, bool descending = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether an entity with the given identifier exists in the database.
    /// </summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> if the entity exists.</returns>
    Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts the entities.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The number of entities.</returns>
    Task<int> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts tracking an entity for insertion.
    /// </summary>
    /// <param name="entity">The entity to add.</param>
    void Add(TEntity entity);

    /// <summary>
    /// Starts tracking a set of entities for insertion.
    /// </summary>
    /// <param name="entities">The entities to add.</param>
    void AddRange(IEnumerable<TEntity> entities);

    /// <summary>
    /// Marks an entity as modified.
    /// </summary>
    /// <param name="entity">The entity to update.</param>
    void Update(TEntity entity);

    /// <summary>
    /// Marks a set of entities as modified.
    /// </summary>
    /// <param name="entities">The entities to update.</param>
    void UpdateRange(IEnumerable<TEntity> entities);

    /// <summary>
    /// Marks an entity for deletion.
    /// </summary>
    /// <param name="entity">The entity to delete.</param>
    void Delete(TEntity entity);

    /// <summary>
    /// Marks a set of entities for deletion.
    /// </summary>
    /// <param name="entities">The entities to delete.</param>
    void DeleteRange(IEnumerable<TEntity> entities);

    /// <summary>
    /// Finds an entity by its identifier and, if it exists, marks it for deletion.
    /// </summary>
    /// <param name="id">The identifier of the entity to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> if the entity was found.</returns>
    Task<bool> RemoveByIdAsync(TKey id, CancellationToken cancellationToken = default);
}
