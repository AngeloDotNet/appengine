namespace AppEngine.EFCore.Tests.MultiTenancy;

public sealed class MultiTenancyTests : IDisposable
{
    private static readonly Guid tenantA = Guid.NewGuid();
    private static readonly Guid tenantB = Guid.NewGuid();

    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public MultiTenancyTests()
    {
        connection.Open();

        using var db = CreateContext(tenantA);
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task Queries_SeeOnlyTheCurrentTenant_AlsoWithTheSameCachedModel()
    {
        await SeedAsync(tenantA, "of-a");
        await SeedAsync(tenantB, "of-b");

        using var a = CreateContext(tenantA);
        using var b = CreateContext(tenantB);

        Assert.Equal(["of-a"], await a.Documents.Select(d => d.Title).ToListAsync());
        Assert.Equal(["of-b"], await b.Documents.Select(d => d.Title).ToListAsync());
    }

    [Fact]
    public async Task Queries_WithoutTenant_SeeNothing()
    {
        await SeedAsync(tenantA, "of-a");

        using var db = CreateContext(null);

        Assert.Empty(await db.Documents.ToListAsync());
    }

    [Fact]
    public async Task Find_OfAnotherTenant_ReturnsNull()
    {
        var id = await SeedAsync(tenantA, "of-a");

        using var db = CreateContext(tenantB);

        Assert.Null(await db.Documents.FindAsync(id));
    }

    [Fact]
    public async Task IgnoringOnlyTheTenantFilter_ShowsEveryTenant()
    {
        await SeedAsync(tenantA, "of-a");
        await SeedAsync(tenantB, "of-b");

        using var db = CreateContext(tenantA);
        var count = await db.Documents.IgnoreQueryFilters([ModelBuilderExtensions.TenantFilterName])
            .CountAsync();

        Assert.Equal(2, count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Added_GetsTheCurrentTenant(bool sync)
    {
        using var db = CreateContext(tenantA);
        var document = new Document { Title = "new" };
        db.Add(document);

        if (sync)
        {
            db.SaveChanges();
        }
        else
        {
            await db.SaveChangesAsync();
        }

        Assert.Equal(tenantA, document.TenantId);
    }

    [Fact]
    public async Task Added_ForAnotherTenant_IsRejected()
    {
        using var db = CreateContext(tenantA);
        db.Add(new Document { Title = "forged", TenantId = tenantB });

        await Assert.ThrowsAsync<TenantViolationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Added_WithoutTenant_IsRejected()
    {
        using var db = CreateContext(null);
        db.Add(new Document { Title = "orphan", TenantId = tenantA });

        await Assert.ThrowsAsync<TenantViolationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Modified_MovedToAnotherTenant_IsRejected()
    {
        var id = await SeedAsync(tenantA, "of-a");

        using var db = CreateContext(tenantA);
        var document = await db.Documents.SingleAsync(d => d.Id == id);
        document.TenantId = tenantB;

        await Assert.ThrowsAsync<TenantViolationException>(() => db.SaveChangesAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EntityReadFromAnotherTenant_CannotBeChangedOrDeleted(bool delete)
    {
        var id = await SeedAsync(tenantA, "of-a");

        using var db = CreateContext(tenantB);
        var document = await db.Documents.IgnoreQueryFilters().SingleAsync(d => d.Id == id);

        if (delete)
        {
            db.Remove(document);
        }
        else
        {
            document.Title = "changed";
        }

        await Assert.ThrowsAsync<TenantViolationException>(() => db.SaveChangesAsync());
    }

    // L'entità agganciata dichiara il tenant corrente ma ha la chiave di una riga di un altro tenant
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AttachedEntity_WithTheKeyOfAnotherTenant_DoesNotTouchTheRow(bool delete)
    {
        var id = await SeedAsync(tenantA, "of-a");

        using (var db = CreateContext(tenantB))
        {
            var forged = new Document { Id = id, TenantId = tenantB, Title = "changed" };

            if (delete)
            {
                db.Remove(forged);
            }
            else
            {
                db.Update(forged);
            }

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }

        using var check = CreateContext(tenantA);
        Assert.Equal("of-a", (await check.Documents.SingleAsync()).Title);
    }

    [Fact]
    public async Task TenantEntity_WithoutTheQueryFilter_IsRejectedOnSave()
    {
        var options = new DbContextOptionsBuilder<UnfilteredContext>().UseSqlite(connection)
            .AddInterceptors(new TenantSaveChangesInterceptor<Guid>()).Options;

        using var db = new UnfilteredContext(options, new FixedTenant(tenantA));
        db.Add(new Document { Title = "x" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void TenantEntity_WithAnotherIdentifierType_StopsTheModel()
    {
        var options = new DbContextOptionsBuilder<WrongTypeContext>().UseSqlite(connection).Options;
        using var db = new WrongTypeContext(options, new FixedTenant(tenantA));

        Assert.Throws<InvalidOperationException>(() => db.Model);
    }

    [Fact]
    public void TenantEntity_UnderARootWithoutTenant_StopsTheModel()
    {
        var options = new DbContextOptionsBuilder<HierarchyContext>().UseSqlite(connection).Options;
        using var db = new HierarchyContext(options, new FixedTenant(tenantA));

        Assert.Throws<InvalidOperationException>(() => db.Model);
    }

    private TenantContext CreateContext(Guid? tenant)
    {
        var options = new DbContextOptionsBuilder<TenantContext>().UseSqlite(connection)
            .AddInterceptors(new TenantSaveChangesInterceptor<Guid>()).Options;

        return new TenantContext(options, new FixedTenant(tenant));
    }

    private async Task<int> SeedAsync(Guid tenant, string title)
    {
        using var db = CreateContext(tenant);
        var document = new Document { Title = title };
        db.Add(document);
        await db.SaveChangesAsync();

        return document.Id;
    }

    private sealed class FixedTenant(Guid? tenant) : ICurrentTenant<Guid>
    {
        public bool HasTenant => tenant is not null;

        public Guid TenantId => tenant.GetValueOrDefault();
    }

    private sealed class Document : ITenantEntity<Guid>
    {
        public int Id { get; set; }

        public Guid TenantId { get; set; }

        public string Title { get; set; } = "";
    }

    private sealed class TenantContext(DbContextOptions<TenantContext> options, ICurrentTenant<Guid> tenant)
        : DbContext(options), ITenantContext<Guid>
    {
        public ICurrentTenant<Guid> CurrentTenant => tenant;

        public DbSet<Document> Documents => Set<Document>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Document>();
            modelBuilder.ApplyTenantQueryFilter<Guid>(this);
        }
    }

    private sealed class UnfilteredContext(DbContextOptions<UnfilteredContext> options, ICurrentTenant<Guid> tenant)
        : DbContext(options), ITenantContext<Guid>
    {
        public ICurrentTenant<Guid> CurrentTenant => tenant;

        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Document>();
    }

    private sealed class WrongTypeContext(DbContextOptions<WrongTypeContext> options, ICurrentTenant<Guid> tenant)
        : DbContext(options), ITenantContext<Guid>
    {
        public ICurrentTenant<Guid> CurrentTenant => tenant;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IntDocument>();
            modelBuilder.ApplyTenantQueryFilter<Guid>(this);
        }
    }

    private sealed class HierarchyContext(DbContextOptions<HierarchyContext> options, ICurrentTenant<Guid> tenant)
        : DbContext(options), ITenantContext<Guid>
    {
        public ICurrentTenant<Guid> CurrentTenant => tenant;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Root>();
            modelBuilder.Entity<Child>();
            modelBuilder.ApplyTenantQueryFilter<Guid>(this);
        }
    }

    private class Root
    {
        public int Id { get; set; }
    }

    private sealed class Child : Root, ITenantEntity<Guid>
    {
        public Guid TenantId { get; set; }
    }

    private sealed class IntDocument : ITenantEntity<int>
    {
        public int Id { get; set; }

        public int TenantId { get; set; }
    }
}
