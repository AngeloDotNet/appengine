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
    /// Runs the operation in a transaction, committed on success and rolled back on error, through the execution strategy of the context.
    /// </summary>
    /// <param name="operation">The whole unit of work; it may run more than once when the execution strategy retries it.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="InvalidOperationException">A transaction is already active.</exception>
    /// <remarks>
    /// The change tracker is cleared before every retry and after a final failure, so load and create the entities inside <paramref name="operation"/>.
    /// A commit that reaches the database but reports a failure is retried too: make the operation safe to repeat, for example with a unique constraint.
    /// </remarks>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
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