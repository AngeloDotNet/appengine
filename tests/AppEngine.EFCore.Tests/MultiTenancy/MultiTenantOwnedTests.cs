namespace AppEngine.EFCore.Tests.MultiTenancy;

public sealed class MultiTenantOwnedTests : IDisposable
{
    private static readonly Guid tenantA = Guid.NewGuid();
    private static readonly Guid tenantB = Guid.NewGuid();

    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly int id;

    public MultiTenantOwnedTests()
    {
        connection.Open();

        using var db = CreateContext(tenantA);
        db.Database.EnsureCreated();
        var order = new Order { Address = new Address { City = "of-a" }, Lines = [new Line { Text = "of-a" }] };
        db.Add(order);
        db.SaveChanges();
        id = order.Id;
    }

    public void Dispose() => connection.Dispose();

    // L'entità agganciata ha la chiave di una riga di un altro tenant e cambia solo i dati owned
    [Fact]
    public async Task OwnedReference_OfAnotherTenant_CannotBeChanged()
    {
        using (var db = CreateContext(tenantB))
        {
            var forged = new Order { Id = id, TenantId = tenantB, Address = new Address { City = "of-a" } };
            db.Attach(forged);
            forged.Address.City = "changed";

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }

        using var check = CreateContext(tenantA);
        Assert.Equal("of-a", (await check.Orders.SingleAsync()).Address!.City);
    }

    [Fact]
    public async Task OwnedCollection_OfAnotherTenant_CannotGetNewItems()
    {
        using (var db = CreateContext(tenantB))
        {
            var forged = new Order { Id = id, TenantId = tenantB };
            db.Attach(forged);
            forged.Lines.Add(new Line { Text = "intruder" });

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }

        using var check = CreateContext(tenantA);
        Assert.Equal("of-a", Assert.Single((await check.Orders.SingleAsync()).Lines).Text);
    }

    [Fact]
    public async Task OwnedData_OfTheCurrentTenant_CanBeChanged()
    {
        using (var db = CreateContext(tenantA))
        {
            var order = await db.Orders.SingleAsync();
            order.Address!.City = "new-city";
            order.Lines.Add(new Line { Text = "second" });
            await db.SaveChangesAsync();
        }

        using var check = CreateContext(tenantA);
        var saved = await check.Orders.SingleAsync();
        Assert.Equal("new-city", saved.Address!.City);
        Assert.Equal(2, saved.Lines.Count);
    }

    [Fact]
    public async Task ManyOwners_EveryOwnedChangeIsSaved()
    {
        using (var db = CreateContext(tenantA))
        {
            db.AddRange(Enumerable.Range(0, 3).Select(i => new Order { Address = new Address { City = $"city-{i}", Geo = new Geo { Zone = "old" } } }));
            await db.SaveChangesAsync();
        }

        using (var db = CreateContext(tenantA))
        {
            foreach (var order in await db.Orders.ToListAsync())
            {
                // Il dato annidato risale due livelli prima di arrivare al proprietario
                order.Address!.Geo ??= new Geo();
                order.Address.Geo.Zone = $"zone-of-{order.Id}";
            }

            await db.SaveChangesAsync();
        }

        using var check = CreateContext(tenantA);
        Assert.All(await check.Orders.ToListAsync(), order => Assert.Equal($"zone-of-{order.Id}", order.Address!.Geo!.Zone));
    }

    // Un ordine lecito nello stesso salvataggio non copre quello con la chiave di un altro tenant
    [Fact]
    public async Task OwnedData_OfAnotherTenantAmongOwnOrders_RejectsTheWholeSave()
    {
        using (var db = CreateContext(tenantB))
        {
            db.Add(new Order { Address = new Address { City = "of-b" } });
            var forged = new Order { Id = id, TenantId = tenantB, Address = new Address { City = "of-a" } };
            db.Attach(forged);
            forged.Address.City = "changed";

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }

        using var check = CreateContext(tenantA);
        Assert.Equal("of-a", (await check.Orders.SingleAsync()).Address!.City);
    }

    private OrderContext CreateContext(Guid tenant)
    {
        var options = new DbContextOptionsBuilder<OrderContext>().UseSqlite(connection)
            .AddInterceptors(new TenantSaveChangesInterceptor<Guid>()).Options;

        return new OrderContext(options, new FixedTenant(tenant));
    }

    private sealed class FixedTenant(Guid tenant) : ICurrentTenant<Guid>
    {
        public bool HasTenant => true;

        public Guid TenantId => tenant;
    }

    private sealed class Order : ITenantEntity<Guid>
    {
        public int Id { get; set; }

        public Guid TenantId { get; set; }

        public Address? Address { get; set; }

        public List<Line> Lines { get; set; } = [];
    }

    private sealed class Address
    {
        public string City { get; set; } = "";

        public Geo? Geo { get; set; }
    }

    private sealed class Geo
    {
        public string Zone { get; set; } = "";
    }

    private sealed class Line
    {
        public int Id { get; set; }

        public string Text { get; set; } = "";
    }

    private sealed class OrderContext(DbContextOptions<OrderContext> options, ICurrentTenant<Guid> tenant)
        : DbContext(options), ITenantContext<Guid>
    {
        public ICurrentTenant<Guid> CurrentTenant => tenant;

        public DbSet<Order> Orders => Set<Order>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>(order =>
            {
                order.OwnsOne(o => o.Address, address => address.OwnsOne(a => a.Geo));
                order.OwnsMany(o => o.Lines, lines => lines.HasKey(line => line.Id));
            });
            modelBuilder.ApplyTenantQueryFilter<Guid>(this);
        }
    }
}
