namespace AppEngine.EFCore.UnitOfWork.Tests;

public class UnitOfWorkExecuteTests : IAsyncLifetime
{
    private sealed class RetryOnTimeout(ExecutionStrategyDependencies dependencies) : ExecutionStrategy(dependencies, 2, TimeSpan.Zero)
    {
        protected override bool ShouldRetryOn(Exception exception) => exception is TimeoutException;
    }

    private sealed class FailingCommit : DbTransactionInterceptor
    {
        public int Failures { get; set; }

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default) =>
            Failures-- > 0 ? throw new TimeoutException("commit") : ValueTask.FromResult(result);
    }

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly FailingCommit commitFailure = new();
    private TestDbContext context = null!;
    private UnitOfWork<TestDbContext> uow = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection, sqlite => sqlite.ExecutionStrategy(dependencies => new RetryOnTimeout(dependencies)))
            .AddInterceptors(commitFailure)
            .Options);
        await context.Database.EnsureCreatedAsync();
        uow = new UnitOfWork<TestDbContext>(context);
    }

    public async Task DisposeAsync()
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }

    private async Task AddAsync(string label, CancellationToken cancellationToken)
    {
        context.Tags.Add(new Tag { Label = label });
        await uow.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<string>> StoredLabelsAsync() => await context.Tags.AsNoTracking().OrderBy(t => t.Id).Select(t => t.Label).ToListAsync();

    [Fact]
    public async Task Success_CommitsEveryChange()
    {
        await uow.ExecuteInTransactionAsync(async ct =>
        {
            await AddAsync("a", ct);
            await AddAsync("b", ct);
        });

        Assert.Null(context.Database.CurrentTransaction);
        Assert.Equal(["a", "b"], await StoredLabelsAsync());
    }

    [Fact]
    public async Task Error_RollsBackAndRethrowsWithoutRetrying()
    {
        var attempts = 0;

        await Assert.ThrowsAsync<NotSupportedException>(() => uow.ExecuteInTransactionAsync(async ct =>
        {
            attempts++;
            await AddAsync("a", ct);
            throw new NotSupportedException();
        }));

        Assert.Equal(1, attempts);
        Assert.Null(context.Database.CurrentTransaction);
        Assert.Empty(await StoredLabelsAsync());
    }

    [Fact]
    public async Task TransientErrorInTheOperation_IsRetriedFromAClearContext()
    {
        var attempts = 0;

        await uow.ExecuteInTransactionAsync(async ct =>
        {
            await AddAsync("a", ct);

            if (++attempts == 1)
            {
                throw new TimeoutException();
            }
        });

        Assert.Equal(2, attempts);
        Assert.Equal(["a"], await StoredLabelsAsync());
        Assert.Single(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task TransientErrorOnCommit_IsRetried()
    {
        commitFailure.Failures = 1;

        await uow.ExecuteInTransactionAsync(ct => AddAsync("a", ct));

        Assert.Equal(["a"], await StoredLabelsAsync());
    }

    [Fact]
    public async Task ExhaustedRetries_ThrowAndLeaveNoTransaction()
    {
        commitFailure.Failures = int.MaxValue;

        await Assert.ThrowsAsync<RetryLimitExceededException>(() => uow.ExecuteInTransactionAsync(ct => AddAsync("a", ct)));

        Assert.Null(context.Database.CurrentTransaction);
        Assert.Empty(await StoredLabelsAsync());
    }

    [Fact]
    public async Task FinalFailure_LeavesNoEntityInTheContext()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() => uow.ExecuteInTransactionAsync(async ct =>
        {
            await AddAsync("a", ct);
            context.Tags.Add(new Tag { Label = "pending" });
            throw new NotSupportedException();
        }));

        // Senza svuotare il contesto, il salvataggio successivo scriverebbe fuori transazione le entità annullate
        Assert.Empty(context.ChangeTracker.Entries());
        await uow.SaveChangesAsync();
        Assert.Empty(await StoredLabelsAsync());
    }

    [Fact]
    public async Task ActiveTransaction_Throws()
    {
        await uow.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.ExecuteInTransactionAsync(_ => Task.CompletedTask));

        Assert.NotNull(context.Database.CurrentTransaction);
    }

    [Fact]
    public async Task NullOperation_Throws() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => uow.ExecuteInTransactionAsync(null!));

    [Fact]
    public async Task CancellationToken_IsPassedToTheOperation()
    {
        using var source = new CancellationTokenSource();
        var received = CancellationToken.None;

        await uow.ExecuteInTransactionAsync(ct =>
        {
            received = ct;
            return Task.CompletedTask;
        }, source.Token);

        Assert.Equal(source.Token, received);
    }
}
