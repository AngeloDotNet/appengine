using AppEngine.EFCore.Entities;
using AppEngine.EFCore.Interceptors;
using AppEngine.EFCore.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AppEngine.EFCore.Tests.Interceptors;

/// <summary>
/// La cancellazione logica di un padre non deve perdere i dati collegati raggiunti dalla cascata di EF Core.
/// </summary>
public sealed class SoftDeleteCascadeTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly DbContextOptions<CascadeContext> options;

    public SoftDeleteCascadeTests()
    {
        connection.Open();
        options = new DbContextOptionsBuilder<CascadeContext>()
            .UseSqlite(connection)
            .AddInterceptors(new SoftDeleteInterceptor(new StubUser()))
            .Options;

        using var context = new CascadeContext(options);
        context.Database.EnsureCreated();
        context.Add(new Customer
        {
            Id = 1,
            Address = new Address { City = "Roma", Geo = new Geo { Zone = "nord" } },
            Phones = [new Phone { Number = "1" }],
            Orders = [new Order { Id = 1, Code = "a", Lines = [new OrderLine { Id = 1 }] }],
            Invoices = [new Invoice { Id = 1 }],
            Drafts = [new Draft { Id = 1 }],
            Attachments = [new Attachment { Id = 1 }],
            Labels = [new Label { Id = 1 }]
        });
        context.SaveChanges();
    }

    public void Dispose() => connection.Dispose();

    [Theory]
    [InlineData(false, CascadeTiming.Immediate)]
    [InlineData(true, CascadeTiming.Immediate)]
    [InlineData(false, CascadeTiming.OnSaveChanges)]
    [InlineData(true, CascadeTiming.OnSaveChanges)]
    public async Task SoftDelete_Parent_KeepsRelatedData(bool synchronous, CascadeTiming timing)
    {
        await using (var context = new CascadeContext(options))
        {
            context.ChangeTracker.CascadeDeleteTiming = timing;
            context.Remove(await LoadAsync(context));

            if (synchronous)
            {
                context.SaveChanges();
            }
            else
            {
                await context.SaveChangesAsync();
            }
        }

        await using var verify = new CascadeContext(options);
        var customer = await LoadAsync(verify);
        Assert.True(customer.IsDeleted);
        Assert.Equal("Roma", customer.Address?.City);
        Assert.Equal("nord", customer.Address?.Geo?.Zone);
        Assert.Equal("1", Assert.Single(customer.Phones).Number);
        Assert.Single(Assert.Single(customer.Orders).Lines);
        Assert.Single(customer.Invoices);
        Assert.Single(customer.Labels);
        var draft = Assert.Single(customer.Drafts);
        Assert.True(draft.IsDeleted);
        Assert.Equal(1, Assert.Single(customer.Attachments).CustomerId);
    }

    [Fact]
    public async Task SoftDelete_ModifiedRelatedData_SavesTheChanges()
    {
        await using (var context = new CascadeContext(options))
        {
            var customer = await LoadAsync(context);
            customer.Address!.City = "Milano";
            customer.Orders.Single().Code = "b";
            customer.Invoices.Single().CreatedBy = "bob";
            context.Remove(customer);
            await context.SaveChangesAsync();
        }

        await using var verify = new CascadeContext(options);
        var saved = await LoadAsync(verify);
        Assert.Equal("Milano", saved.Address?.City);
        Assert.Equal("b", saved.Orders.Single().Code);
        var invoice = saved.Invoices.Single();
        Assert.Equal("bob", invoice.CreatedBy);
        Assert.Equal("alice", invoice.UpdatedBy);
    }

    [Fact]
    public async Task SoftDelete_ChildMovedToAnotherParent_KeepsTheNewParent()
    {
        await using (var context = new CascadeContext(options))
        {
            context.Add(new Customer { Id = 2 });
            await context.SaveChangesAsync();
        }

        await using (var context = new CascadeContext(options))
        {
            var customer = await LoadAsync(context);
            customer.Attachments.Single().CustomerId = 2;
            context.Remove(customer);
            await context.SaveChangesAsync();
        }

        await using var verify = new CascadeContext(options);
        Assert.Equal(2, (await verify.Set<Attachment>().SingleAsync()).CustomerId);
    }

    [Fact]
    public async Task HardDelete_Parent_StillCascades()
    {
        await using (var context = new CascadeContext(options))
        {
            var order = await context.Set<Order>().Include(o => o.Lines).SingleAsync();
            context.Remove(order);
            await context.SaveChangesAsync();
        }

        await using var verify = new CascadeContext(options);
        Assert.Empty(await verify.Set<Order>().ToListAsync());
        Assert.Empty(await verify.Set<OrderLine>().ToListAsync());
    }

    private static Task<Customer> LoadAsync(CascadeContext context)
        => context.Set<Customer>()
            .Include(c => c.Orders).ThenInclude(o => o.Lines)
            .Include(c => c.Invoices)
            .Include(c => c.Drafts)
            .Include(c => c.Attachments)
            .Include(c => c.Labels)
            .SingleAsync(c => c.Id == 1);

    private sealed class StubUser : ICurrentUserService
    {
        public string? UserName => "alice";
        public string? UserId => "1";
        public bool IsAuthenticated => true;
    }

    private sealed class Customer : BaseSoftDelete<int>
    {
        public Address? Address { get; set; }
        public List<Phone> Phones { get; set; } = [];
        public List<Order> Orders { get; set; } = [];
        public List<Invoice> Invoices { get; set; } = [];
        public List<Draft> Drafts { get; set; } = [];
        public List<Attachment> Attachments { get; set; } = [];
        public List<Label> Labels { get; set; } = [];
    }

    private sealed class Address
    {
        public string City { get; set; } = string.Empty;
        public Geo? Geo { get; set; }
    }

    private sealed class Geo
    {
        public string Zone { get; set; } = string.Empty;
    }

    private sealed class Phone
    {
        public string Number { get; set; } = string.Empty;
    }

    private sealed class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string Code { get; set; } = string.Empty;
        public List<OrderLine> Lines { get; set; } = [];
    }

    private sealed class OrderLine
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
    }

    private sealed class Invoice : BaseAuditable<int>
    {
        public int CustomerId { get; set; }
    }

    private sealed class Draft : BaseSoftDelete<int>
    {
        public int CustomerId { get; set; }
    }

    private sealed class Attachment
    {
        public int Id { get; set; }
        public int? CustomerId { get; set; }
    }

    private sealed class Label
    {
        public int Id { get; set; }
        public List<Customer> Customers { get; set; } = [];
    }

    private sealed class CascadeContext(DbContextOptions<CascadeContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Customer>(customer =>
            {
                customer.OwnsOne(c => c.Address, address => address.OwnsOne(a => a.Geo));
                customer.OwnsMany(c => c.Phones, phone => phone.HasKey(p => p.Number));
                customer.HasMany(c => c.Orders).WithOne().HasForeignKey(o => o.CustomerId);
                customer.HasMany(c => c.Invoices).WithOne().HasForeignKey(i => i.CustomerId);
                customer.HasMany(c => c.Drafts).WithOne().HasForeignKey(d => d.CustomerId);
                customer.HasMany(c => c.Attachments).WithOne().HasForeignKey(a => a.CustomerId);
                customer.HasMany(c => c.Labels).WithMany(l => l.Customers);
            });
            modelBuilder.Entity<Order>().HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.OrderId);
        }
    }
}
