namespace AppEngine.EFCore.UnitOfWork.Interfaces;

/// <summary>
/// Coordinates the persistence of the changes made through the repositories, and their transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves all the pending changes.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Begins a database transaction; nothing happens when one is already active.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Commits the active transaction, if any.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Rolls back the active transaction, if any.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}