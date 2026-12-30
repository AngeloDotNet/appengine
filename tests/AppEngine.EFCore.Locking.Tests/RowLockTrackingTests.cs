using AppEngine.EFCore.Locking;

using Microsoft.Data.Sqlite;

namespace AppEngine.EFCore.Locking.Tests;

/// <summary>
/// Tests of how the locked read treats the change tracker. They run on SQLite: the SQL has no lock hint.
/// </summary>
public sealed class RowLockTrackingTests : IDisposable
{
    private const string Sql = "SELECT * FROM \"Products\" WHERE \"Code\" = @appengine_key";

    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public RowLockTrackingTests()
    {
        connection.Open();
        using var db = Create();
        db.Database.EnsureCreated();
        db.Add(new Product { Code = "ABC", Quantity = 10, Note = new Note { Text = "first" }, Tags = [new Tag { Id = 1, Name = "old" }] });
        db.SaveChanges();
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task Tracked_ReadWithAKeyEqualOnlyForTheDatabase_IsRefreshed()
    {
        using var db = Create();
        var stale = await db.Set<Product>().SingleAsync();
        await ChangeAsync(p => p.Quantity = 3);

        var read = await ReadAsync(db, "abc");

        Assert.Same(stale, read);
        Assert.Equal(3, read!.Quantity);
    }

    [Fact]
    public async Task Tracked_WithPendingChanges_AndAKeyEqualOnlyForTheDatabase_Throws()
    {
        using var db = Create();
        var stale = await db.Set<Product>().SingleAsync();
        stale.Quantity = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => ReadAsync(db, "abc"));
    }

    [Fact]
    public async Task Tracked_OwnedValues_AreRefreshed()
    {
        using var db = Create();
        var stale = await db.Set<Product>().SingleAsync();
        await ChangeAsync(p => p.Note!.Text = "second");

        var read = await ReadAsync(db, "ABC");

        Assert.Same(stale, read);
        Assert.Equal("second", read!.Note!.Text);
    }

    [Fact]
    public async Task Tracked_WithPendingChangesOnlyInTheOwnedValues_Throws()
    {
        using var db = Create();
        var stale = await db.Set<Product>().SingleAsync();
        stale.Note!.Text = "mine";

        await Assert.ThrowsAsync<InvalidOperationException>(() => ReadAsync(db, "ABC"));
        Assert.Equal("mine", stale.Note.Text);
    }

    [Fact]
    public async Task ContextWithoutTracking_ReturnsATrackedEntity()
    {
        using var db = Create();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;

        var read = await ReadAsync(db, "ABC");

        Assert.Equal(EntityState.Unchanged, db.Entry(read!).State);
    }

    [Fact]
    public async Task Tracked_OwnedCollectionAndRemovedValues_AreRefreshed_AndNothingIsPending()
    {
        using var db = Create();
        var stale = await db.Set<Product>().SingleAsync();
        await ChangeAsync(p =>
        {
            p.Note = null;
            p.Tags.Clear();
            p.Tags.Add(new Tag { Id = 2, Name = "new" });
        });

        var read = await ReadAsync(db, "ABC");

        Assert.Same(stale, read);
        Assert.Null(read!.Note);
        Assert.Equal("new", Assert.Single(read.Tags).Name);
        db.ChangeTracker.DetectChanges();
        Assert.False(db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Tracked_WithARemovedOwnedValue_Throws()
    {
        using var db = Create();
        var stale = await db.Set<Product>().SingleAsync();
        stale.Note = null;

        await Assert.ThrowsAsync<InvalidOperationException>(() => ReadAsync(db, "ABC"));
    }

    private static Task<Product?> ReadAsync(ProductContext db, string key)
        => RowLock.ReadUnderLockAsync<Product>(db, db.Model.FindEntityType(typeof(Product))!.FindPrimaryKey()!.Properties[0],
            Sql, Sql, key, CancellationToken.None);

    private async Task ChangeAsync(Action<Product> change)
    {
        using var writer = Create();
        change(await writer.Set<Product>().SingleAsync());
        await writer.SaveChangesAsync();
    }

    private ProductContext Create()
        => new(new DbContextOptionsBuilder<ProductContext>().UseSqlite(connection).Options);

    private sealed class Product
    {
        public string Code { get; set; } = "";

        public int Quantity { get; set; }

        public Note? Note { get; set; }

        public List<Tag> Tags { get; set; } = [];
    }

    private sealed class Tag
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";
    }

    private sealed class Note
    {
        public string Text { get; set; } = "";
    }

    private sealed class ProductContext(DbContextOptions<ProductContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.Entity<Product>(product =>
            {
                product.ToTable("Products");
                product.HasKey(p => p.Code);
                product.Property(p => p.Code).UseCollation("NOCASE");
                product.OwnsOne(p => p.Note);
                product.OwnsMany(p => p.Tags, tags => tags.Property(t => t.Id).ValueGeneratedNever());
            });
    }
}
