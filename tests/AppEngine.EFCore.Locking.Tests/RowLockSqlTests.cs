using AppEngine.EFCore.Locking;

namespace AppEngine.EFCore.Locking.Tests;

/// <summary>
/// Row lock tests that need no server: argument checks and SQL text.
/// </summary>
public sealed class RowLockSqlTests
{
    private const string SqlServer = "Server=unused;Database=unused";
    private const string Postgres = "Host=unused;Database=unused";

    [Fact]
    public void Sql_SqlServer_LocksWithHints()
    {
        using var db = Create(o => o.UseSqlServer(SqlServer));

        var sql = RowLock.BuildSql(db, db.Model.FindEntityType(typeof(Item))!, forUpdate: true);

        Assert.StartsWith("SELECT [", sql);
        Assert.Contains("FROM [shop].[Items] WITH (UPDLOCK, ROWLOCK) WHERE [item_id] = @appengine_key", sql);
    }

    [Fact]
    public void Sql_SqlServer_PreReadReleasesItsLock_WhenTheIsolationWouldKeepIt()
    {
        using var db = Create(o => o.UseSqlServer(SqlServer));

        var sql = RowLock.BuildSql(db, db.Model.FindEntityType(typeof(Item))!, forUpdate: false, releaseReadLock: true);

        Assert.Contains("FROM [shop].[Items] WITH (READCOMMITTEDLOCK) WHERE", sql);
    }

    [Fact]
    public void Sql_PostgreSql_LocksForUpdate_AndSelectsTheSystemColumn()
    {
        using var db = Create(o => o.UseNpgsql(Postgres));

        var sql = RowLock.BuildSql(db, db.Model.FindEntityType(typeof(Item))!, forUpdate: true);

        Assert.Contains("xmin", sql);
        Assert.EndsWith("FROM shop.\"Items\" WHERE item_id = @appengine_key FOR UPDATE", sql);
    }

    [Fact]
    public void Sql_WithoutLock_HasNoHint()
    {
        using var db = Create(o => o.UseSqlServer(SqlServer));

        var sql = RowLock.BuildSql(db, db.Model.FindEntityType(typeof(Item))!, forUpdate: false);

        Assert.DoesNotContain("UPDLOCK", sql);
    }

    [Fact]
    public async Task WithoutTransaction_Throws()
    {
        using var db = Create(o => o.UseSqlServer(SqlServer));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => db.FindForUpdateAsync<Item>(1));

        Assert.Contains("transaction", error.Message);
    }

    [Fact]
    public async Task UnsupportedProvider_Throws()
    {
        using var db = Create(o => o.UseSqlite("Data Source=:memory:"));

        await Assert.ThrowsAsync<NotSupportedException>(() => db.FindForUpdateAsync<Item>(1));
    }

    [Fact]
    public async Task WrongKeyType_Throws()
    {
        using var db = Create(o => o.UseSqlServer(SqlServer));

        await Assert.ThrowsAsync<ArgumentException>(() => db.FindForUpdateAsync<Item>("1"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => db.FindForUpdateAsync<Item>(null!));
    }

    [Fact]
    public async Task CompositeKeyOrUnmappedType_Throws()
    {
        using var db = Create(o => o.UseSqlServer(SqlServer));

        await Assert.ThrowsAsync<NotSupportedException>(() => db.FindForUpdateAsync<Pair>(1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.FindForUpdateAsync<RowLockSqlTests>(1));
    }

    private static LockContext Create(Action<DbContextOptionsBuilder<LockContext>> configure)
    {
        var options = new DbContextOptionsBuilder<LockContext>();
        configure(options);

        return new LockContext(options.Options);
    }

    private sealed class Item
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public uint Version { get; set; }
    }

    private sealed class Pair
    {
        public int Left { get; set; }

        public int Right { get; set; }
    }

    private sealed class LockContext(DbContextOptions<LockContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Item>(item =>
            {
                item.ToTable("Items", "shop");
                item.Property(i => i.Id).HasColumnName("item_id");
                item.Property(i => i.Version).IsRowVersion();
            });
            modelBuilder.Entity<Pair>().HasKey(p => new { p.Left, p.Right });
        }
    }
}
