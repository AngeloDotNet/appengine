namespace AppEngine.EFCore.UnitOfWork;

/// <summary>
/// Unit of work implemented on top of an EF Core database context.
/// </summary>
public sealed class UnitOfWork<TDbContext>(TDbContext dbContext) : IUnitOfWork where TDbContext : DbContext
{
    private readonly TDbContext dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    private IDbContextTransaction? transaction;

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);

    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (dbContext.Database.CurrentTransaction != null)
        {
            throw new InvalidOperationException("ExecuteInTransactionAsync cannot run while a transaction is already active.");
        }

        var isRetry = false;

        try
        {
            await dbContext.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
            {
                // Le entità del tentativo annullato risultano salvate (o ancora da salvare): il nuovo tentativo riparte pulito
                if (isRetry)
                {
                    dbContext.ChangeTracker.Clear();
                }

                isRetry = true;
                await BeginTransactionAsync(token);

                try
                {
                    await operation(token);
                    await CommitTransactionAsync(token);
                }
                finally
                {
                    // Ancora aperta solo se qualcosa è fallito: il rilascio la annulla, senza coprire l'errore originale
                    if (transaction != null)
                    {
                        await ReleaseTransactionAsync();
                    }
                }
            }, cancellationToken);
        }
        catch
        {
            // Le entità annullate risultano salvate o ancora da salvare: un salvataggio successivo le scriverebbe fuori transazione
            dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (transaction == null)
            transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (transaction != null)
        {
            try
            {
                await transaction.CommitAsync(cancellationToken);
            }
            finally
            {
                await ReleaseTransactionAsync();
            }
        }
    }

    /// <inheritdoc />
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (transaction != null)
        {
            try
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            finally
            {
                await ReleaseTransactionAsync();
            }
        }
    }

    // Va rilasciata anche se commit o rollback falliscono, altrimenti la BeginTransactionAsync successiva non fa nulla
    private async ValueTask ReleaseTransactionAsync()
    {
        // Il campo si azzera prima: se anche il rilascio fallisce, la unit of work resta utilizzabile
        var current = transaction!;
        transaction = null;
        await current.DisposeAsync();
    }
}