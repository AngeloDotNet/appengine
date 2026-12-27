using AppEngine.EFCore.Entities.Interfaces;
using AppEngine.EFCore.Options;
using AppEngine.EFCore.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OperationResults;

namespace AppEngine.EFCore.Repositories;

/// <summary>
/// Generic repository built on an EF Core database context. It never saves the changes.
/// </summary>
/// <param name="dbContext">The database context used by the repository.</param>
/// <param name="sortMap">The allowed orderings of the entity.</param>
/// <param name="paging">The limits of paged queries.</param>
public class Repository<TEntity, TKey, TDbContext>(TDbContext dbContext, SortMap<TEntity> sortMap, IOptions<PagingOptions> paging)
    : IRepository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>
    where TKey : IEquatable<TKey>
    where TDbContext : DbContext
{
    /// <summary>
    /// The database context used by the repository.
    /// </summary>
    protected readonly TDbContext DbContext = dbContext;

    /// <summary>
    /// The set of entities handled by the repository.
    /// </summary>
    protected readonly DbSet<TEntity> DbSet = dbContext.Set<TEntity>();

    /// <inheritdoc />
    public virtual Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
        => DbSet.FindAsync([id], cancellationToken).AsTask();

    /// <inheritdoc />
    public virtual Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        => DbSet.AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<PaginatedList<TEntity>> GetPagedAsync(int pageNumber, int pageSize, string? sortBy = null,
        bool descending = false, CancellationToken cancellationToken = default)
    {
        if (!paging.Value.IsValid(pageNumber, pageSize))
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize),
                $"pageNumber starts from 1 and pageSize must be between 1 and {paging.Value.MaxPageSize}.");
        }

        var query = DbSet.AsNoTracking();

        // La chiave chiude sempre l'ordinamento: senza, le righe con lo stesso valore potrebbero cambiare pagina
        var ordered = sortMap.Apply(query, sortBy, descending)?.ThenBy(entity => entity.Id)
            ?? (descending ? query.OrderByDescending(entity => entity.Id) : query.OrderBy(entity => entity.Id));

        var totalCount = await DbSet.CountAsync(cancellationToken);
        var items = await ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        // PaginatedList conta le pagine da zero
        return new PaginatedList<TEntity>(items, totalCount, pageNumber - 1, pageSize);
    }

    /// <inheritdoc />
    public virtual Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default)
        => DbSet.AnyAsync(entity => entity.Id.Equals(id), cancellationToken);

    /// <inheritdoc />
    public virtual Task<int> CountAsync(CancellationToken cancellationToken = default)
        => DbSet.CountAsync(cancellationToken);

    /// <inheritdoc />
    public virtual void Add(TEntity entity)
        => DbSet.Add(entity);

    /// <inheritdoc />
    public virtual void AddRange(IEnumerable<TEntity> entities)
        => DbSet.AddRange(entities);

    /// <inheritdoc />
    public virtual void Update(TEntity entity)
        => DbSet.Update(entity);

    /// <inheritdoc />
    public virtual void UpdateRange(IEnumerable<TEntity> entities)
        => DbSet.UpdateRange(entities);

    /// <inheritdoc />
    public virtual void Delete(TEntity entity)
        => DbSet.Remove(entity);

    /// <inheritdoc />
    public virtual void DeleteRange(IEnumerable<TEntity> entities)
        => DbSet.RemoveRange(entities);

    /// <inheritdoc />
    public virtual async Task<bool> RemoveByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        DbSet.Remove(entity);

        return true;
    }
}
