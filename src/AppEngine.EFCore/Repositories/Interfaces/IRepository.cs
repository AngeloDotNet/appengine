using OperationResults;

namespace AppEngine.EFCore.Repositories.Interfaces;

/// <summary>
/// Defines generic data access operations for an entity.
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
    /// Gets one page of entities, without change tracking.
    /// </summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of items in a page.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The requested page with its paging metadata; <c>PageIndex</c> is zero-based.</returns>
    Task<PaginatedList<TEntity>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    /// <summary>
    /// Determines whether an entity with the given identifier exists.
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

    // Asynchronous methods
    /// <summary>
    /// Adds an entity and saves the change.
    /// </summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);
    /// <summary>
    /// Adds a set of entities and saves the change.
    /// </summary>
    /// <param name="entities">The entities to add.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    /// <summary>
    /// Updates an entity and saves the change.
    /// </summary>
    /// <param name="entity">The entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);
    /// <summary>
    /// Updates a set of entities and saves the change.
    /// </summary>
    /// <param name="entities">The entities to update.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    /// <summary>
    /// Deletes an entity and saves the change.
    /// </summary>
    /// <param name="entity">The entity to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default);
    /// <summary>
    /// Deletes a set of entities and saves the change.
    /// </summary>
    /// <param name="entities">The entities to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
    /// <summary>
    /// Deletes the entity with the given identifier, if it exists, and saves the change.
    /// </summary>
    /// <param name="id">The identifier of the entity to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default);

    // Synchronous methods
    /// <summary>
    /// Starts tracking an entity for insertion; the change is saved by the unit of work.
    /// </summary>
    /// <param name="entity">The entity to add.</param>
    void Add(TEntity entity);
    /// <summary>
    /// Starts tracking a set of entities for insertion; the change is saved by the unit of work.
    /// </summary>
    /// <param name="entities">The entities to add.</param>
    void AddRange(IEnumerable<TEntity> entities);
    /// <summary>
    /// Marks an entity as modified; the change is saved by the unit of work.
    /// </summary>
    /// <param name="entity">The entity to update.</param>
    void Update(TEntity entity);
    /// <summary>
    /// Marks a set of entities as modified; the change is saved by the unit of work.
    /// </summary>
    /// <param name="entities">The entities to update.</param>
    void UpdateRange(IEnumerable<TEntity> entities);
    /// <summary>
    /// Marks an entity for deletion; the change is saved by the unit of work.
    /// </summary>
    /// <param name="entity">The entity to delete.</param>
    void Delete(TEntity entity);
    /// <summary>
    /// Marks a set of entities for deletion; the change is saved by the unit of work.
    /// </summary>
    /// <param name="entities">The entities to delete.</param>
    void DeleteRange(IEnumerable<TEntity> entities);
}