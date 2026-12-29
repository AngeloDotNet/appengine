namespace AppEngine.EFCore.UnitOfWork.Tests;

public class UnitOfWorkFailureTests : IDisposable
{
    private sealed class FailingTransaction : DbTransactionInterceptor
    {
        public bool Fail { get; set; }

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default) =>
            Fail ? throw new TimeoutException("commit") : ValueTask.FromResult(result);

        public override ValueTask<InterceptionResult> TransactionRollingBackAsync(DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default) =>
            Fail ? throw new TimeoutException("rollback") : ValueTask.FromResult(result);
    }

    // Transazione il cui rilascio fallisce, come con una connessione caduta
    private sealed class BrokenDispose(DbTransaction inner) : DbTransaction
    {
        public override System.Data.IsolationLevel IsolationLevel => inner.IsolationLevel;
        protected override DbConnection DbConnection => inner.Connection!;
        public override void Commit() => inner.Commit();
        public override void Rollback() => inner.Rollback();

        public override async ValueTask DisposeAsync()
        {
            await inner.DisposeAsync();
            throw new IOException("dispose");
        }
    }

    private sealed class BreakFirstDispose : DbTransactionInterceptor
    {
        public int Started { get; private set; }

        public override ValueTask<DbTransaction> TransactionStartedAsync(DbConnection connection, TransactionEndEventData eventData,
            DbTransaction result, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<DbTransaction>(++Started == 1 ? new BrokenDispose(result) : result);
    }

    private readonly TestDatabase db = new(withInterceptors: false);
    private readonly FailingTransaction failure = new();

    public void Dispose() => db.Dispose();

    private TestDbContext CreateContext() => new(new DbContextOptionsBuilder<TestDbContext>(db.Options).AddInterceptors(failure).Options);

    [Fact]
    public async Task FailedDispose_DoesNotLeaveTheUnitOfWorkStuck()
    {
        var interceptor = new BreakFirstDispose();
        await using var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>(db.Options).AddInterceptors(interceptor).Options);
        var uow = new UnitOfWork<TestDbContext>(context);
        await uow.BeginTransactionAsync();
        await Assert.ThrowsAsync<IOException>(() => uow.CommitTransactionAsync());

        // La richiesta deve arrivare a EF Core, che la esegue o la rifiuta con un errore: mai ignorata in silenzio
        var error = await Record.ExceptionAsync(() => uow.BeginTransactionAsync());

        Assert.True(error is not null || interceptor.Started == 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailedEnd_ReleasesTheTransactionAndAllowsANewOne(bool commit)
    {
        await using var context = CreateContext();
        var uow = new UnitOfWork<TestDbContext>(context);
        await uow.BeginTransactionAsync();
        context.Tags.Add(new Tag { Label = "lost" });
        await uow.SaveChangesAsync();
        failure.Fail = true;

        await Assert.ThrowsAsync<TimeoutException>(() => commit ? uow.CommitTransactionAsync() : uow.RollbackTransactionAsync());

        Assert.Null(context.Database.CurrentTransaction);
        failure.Fail = false;
        // EF Core considera ancora salvata l'entità annullata: il change tracker va svuotato
        context.ChangeTracker.Clear();
        await uow.BeginTransactionAsync();
        context.Tags.Add(new Tag { Label = "kept" });
        await uow.SaveChangesAsync();
        await uow.CommitTransactionAsync();
        await using var verify = db.CreateContext();
        Assert.Equal(["kept"], await verify.Tags.Select(t => t.Label).ToListAsync());
    }
}
