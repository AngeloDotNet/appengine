using AppEngine.EFCore.Common;
using AppEngine.EFCore.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AppEngine.EFCore.Repositories;

/// <summary>
/// Generic repository built on an EF Core database context.
/// </summary>
public class Repository<TEntity, TKey, TDbContext>(TDbContext dbContext) : IRepository<TEntity, TKey>
    where TEntity : class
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
    public virtual async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
        => await DbSet.FindAsync([id], cancellationToken);

    /// <inheritdoc />
    public virtual async Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        => await DbSet.AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<PagedResult<TEntity>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        var totalCount = await DbSet.CountAsync(cancellationToken);

        var items = await DbSet.AsNoTracking()
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TEntity>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    /// <inheritdoc />
    public virtual async Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        return entity is not null;
    }

    /// <inheritdoc />
    public virtual async Task<int> CountAsync(CancellationToken cancellationToken = default)
        => await DbSet.CountAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await DbSet.AddAsync(entity, cancellationToken);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        await DbSet.AddRangeAsync(entities, cancellationToken);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        DbSet.Update(entity);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        DbSet.UpdateRange(entities);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);

        if (entity is not null)
        {
            DbSet.Remove(entity);
            await DbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public virtual async Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        DbSet.Remove(entity);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        DbSet.RemoveRange(entities);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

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
}