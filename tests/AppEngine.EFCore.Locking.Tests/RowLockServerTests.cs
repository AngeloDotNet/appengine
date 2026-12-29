using AppEngine.EFCore.Locking;

namespace AppEngine.EFCore.Locking.Tests;

/// <summary>
/// Test del blocco di riga su un server vero, su un database creato e rimosso da ogni test.
/// Ogni classe derivata indica il motore.
/// </summary>
public abstract class RowLockServerTests(string variable) : IAsyncLifetime
{
    private static readonly Guid tenantA = Guid.NewGuid();
    private static readonly Guid tenantB = Guid.NewGuid();

    private readonly string? server = Environment.GetEnvironmentVariable(variable);
    private readonly string database = $"AppEngineTests_{Guid.NewGuid():N}";

    // Comando che limita l'attesa di un blocco, ed errore che il server dà quando la supera
    protected abstract string LimitLockWait { get; }

    protected abstract void AssertLockTimeout(Exception error);

    protected abstract void UseServer(DbContextOptionsBuilder options, string server, string database);

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(server))
        {
            return;
        }

        using var db = Create(tenantA);
        await db.Database.EnsureCreatedAsync();
        db.Add(new Stock { Code = new Code("a"), Quantity = 10, TenantId = tenantA, Note = new Note { Text = "first" } });
        db.Add(new Stock { Code = new Code("gone"), Quantity = 1, TenantId = tenantA, IsDeleted = true });
        db.Add(new Blob { Id = [1, 2], Quantity = 10 });
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(server))
        {
            return;
        }

        using var db = Create(tenantA);
        await db.Database.EnsureDeletedAsync();
    }

    protected async Task LockedRow_MakesTheOtherTransactionWait_UntilCommitCore()
    {
        using var first = Create(tenantA);
        await using var firstTransaction = await first.Database.BeginTransactionAsync();
        var stock = await first.FindForUpdateAsync<Stock>(new Code("a"));
        Assert.Equal(10, stock!.Quantity);
        Assert.Equal("first", stock.Note!.Text);

        using var second = Create(tenantA);
        await using var secondTransaction = await BeginWithoutWaitingAsync(second);
        var error = await Assert.ThrowsAnyAsync<Exception>(() => second.FindForUpdateAsync<Stock>(new Code("a")));
        AssertLockTimeout(error.GetBaseException());

        stock.Quantity = 7;
        await first.SaveChangesAsync();
        await firstTransaction.CommitAsync();

        // Dopo il timeout PostgreSQL annulla la transazione: ne serve una nuova
        await secondTransaction.DisposeAsync();
        await using var retry = await second.Database.BeginTransactionAsync();

        Assert.Equal(7, (await second.FindForUpdateAsync<Stock>(new Code("a")))!.Quantity);
    }

    protected async Task RowOfAnotherTenant_IsNeitherReturnedNorLockedCore()
    {
        using var other = Create(tenantB);
        await using var otherTransaction = await other.Database.BeginTransactionAsync();
        Assert.Null(await other.FindForUpdateAsync<Stock>(new Code("a")));

        using var owner = Create(tenantA);
        await using var ownerTransaction = await BeginWithoutWaitingAsync(owner);
        Assert.NotNull(await owner.FindForUpdateAsync<Stock>(new Code("a")));
    }

    protected async Task DeletedMissingOrHostileKey_ReturnsNullCore()
    {
        using var db = Create(tenantA);
        await using var transaction = await db.Database.BeginTransactionAsync();

        Assert.Null(await db.FindForUpdateAsync<Stock>(new Code("gone")));
        Assert.Null(await db.FindForUpdateAsync<Stock>(new Code("missing")));
        Assert.Null(await db.FindForUpdateAsync<Stock>(new Code("x' OR 1=1 --")));
    }

    protected async Task AlreadyTracked_IsRefreshedFromTheDatabaseCore()
    {
        using var db = Create(tenantA);
        var stale = await db.Set<Stock>().SingleAsync(s => s.Quantity == 10);

        using (var writer = Create(tenantA))
        {
            (await writer.Set<Stock>().SingleAsync(s => s.Quantity == 10)).Quantity = 3;
            await writer.SaveChangesAsync();
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var locked = await db.FindForUpdateAsync<Stock>(new Code("a"));

        Assert.Same(stale, locked);
        Assert.Equal(3, locked!.Quantity);
    }

    protected async Task TrackedWithPendingChanges_ThrowsCore()
    {
        using var db = Create(tenantA);
        var stock = await db.Set<Stock>().SingleAsync(s => s.Quantity == 10);
        stock.Quantity = 0;
        await using var transaction = await db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.FindForUpdateAsync<Stock>(new Code("a")));
        Assert.Equal(0, stock.Quantity);
    }

    protected async Task NoTrackingContext_SavesTheChangeToTheLockedRowCore()
    {
        using (var db = Create(tenantA))
        {
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
            await using var transaction = await db.Database.BeginTransactionAsync();
            (await db.FindForUpdateAsync<Stock>(new Code("a")))!.Quantity = 6;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        using var check = Create(tenantA);
        Assert.Equal(6, (await check.Set<Stock>().SingleAsync(s => s.Code == new Code("a"))).Quantity);
    }

    // Due array con gli stessi byte non sono «uguali» per Equals
    protected async Task TrackedWithABinaryKey_IsRefreshedFromTheDatabaseCore()
    {
        using var db = Create(tenantA);
        var stale = await db.Set<Blob>().SingleAsync();

        using (var writer = Create(tenantA))
        {
            (await writer.Set<Blob>().SingleAsync()).Quantity = 3;
            await writer.SaveChangesAsync();
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var locked = await db.FindForUpdateAsync<Blob>(new byte[] { 1, 2 });

        Assert.Same(stale, locked);
        Assert.Equal(3, locked!.Quantity);
    }

    private async Task<IAsyncDisposable> BeginWithoutWaitingAsync(DbContext db)
    {
        var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync(LimitLockWait);

        return transaction;
    }

    private StockContext Create(Guid tenant)
    {
        var options = new DbContextOptionsBuilder<StockContext>();
        UseServer(options, server!, database);

        return new StockContext(options.Options, tenant);
    }

    private readonly record struct Code(string Value);

    private sealed class Stock
    {
        public Code Code { get; set; }

        public int Quantity { get; set; }

        public Guid TenantId { get; set; }

        public bool IsDeleted { get; set; }

        public byte[] RowVersion { get; set; } = [];

        public uint Xmin { get; set; }

        public Note? Note { get; set; }
    }

    private sealed class Blob
    {
        public byte[] Id { get; set; } = [];

        public int Quantity { get; set; }
    }

    private sealed class Note
    {
        public string Text { get; set; } = "";
    }

    private sealed class StockContext(DbContextOptions<StockContext> options, Guid tenant) : DbContext(options)
    {
        private readonly Guid tenant = tenant;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Blob>().Property(b => b.Id).HasMaxLength(16);
            modelBuilder.Entity<Stock>(stock =>
            {
                stock.HasKey(s => s.Code);
                stock.Property(s => s.Code).HasConversion(c => c.Value, v => new Code(v)).HasMaxLength(50);
                // Il token di concorrenza di ciascun motore: rowversion per SQL Server, la colonna di sistema xmin per PostgreSQL
                if (Database.IsNpgsql())
                {
                    stock.Ignore(s => s.RowVersion);
                    stock.Property(s => s.Xmin).IsRowVersion();
                }
                else
                {
                    stock.Ignore(s => s.Xmin);
                    stock.Property(s => s.RowVersion).IsRowVersion();
                }

                stock.OwnsOne(s => s.Note);
                stock.HasQueryFilter("Tenant", s => s.TenantId == this.tenant);
                stock.HasQueryFilter("SoftDelete", s => !s.IsDeleted);
            });
        }
    }
}
