using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace AppEngine.EFCore.Tests.Endpoints;

/// <summary>
/// Test del <c>Location</c> restituito dalla <c>POST</c> con chiavi diverse da numeri e stringhe.
/// </summary>
public sealed class GenericCrudEndpointsLocationTests
{
    public sealed class Item<TKey>
    {
        public TKey Id { get; set; } = default!;
    }

    public readonly record struct Code(string Value)
    {
        public override string ToString() => Value;

        public static bool TryParse(string? value, out Code code)
        {
            code = new Code(value ?? string.Empty);
            return value is not null;
        }
    }

    private sealed class SlashGenerator : ValueGenerator<string>
    {
        public override bool GeneratesTemporaryValues => false;

        public override string Next(EntityEntry entry) => "generated/key";
    }

    private sealed class KeyContext<TKey>(DbContextOptions<KeyContext<TKey>> options) : DbContext(options)
    {
        public DbSet<Item<TKey>> Items => Set<Item<TKey>>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            if (typeof(TKey) == typeof(Code))
            {
                modelBuilder.Entity<Item<Code>>().Property(item => item.Id).HasConversion(code => code.Value, value => new Code(value));
            }

            if (typeof(TKey) == typeof(string))
            {
                modelBuilder.Entity<Item<string>>().Property(item => item.Id).HasValueGenerator<SlashGenerator>().ValueGeneratedOnAdd();
            }
        }
    }

    [Fact]
    public Task Create_DateOnlyKey_LocationPointsToTheNewResource() => AssertLocationCanBeReadAsync(new DateOnly(2026, 1, 15));

    [Fact]
    public Task Create_DateTimeKey_LocationPointsToTheNewResource() =>
        AssertLocationCanBeReadAsync(new DateTime(2026, 1, 15, 10, 30, 45, DateTimeKind.Unspecified).AddTicks(1234567));

    [Fact]
    public Task Create_DateTimeOffsetKey_LocationPointsToTheNewResource() =>
        AssertLocationCanBeReadAsync(new DateTimeOffset(2026, 1, 15, 10, 30, 45, TimeSpan.FromHours(1)).AddTicks(1234567));

    [Fact]
    public Task Create_TimeOnlyKey_LocationPointsToTheNewResource() => AssertLocationCanBeReadAsync(new TimeOnly(10, 30, 45, 123));

    [Fact]
    public Task Create_StronglyTypedKey_LocationPointsToTheNewResource() => AssertLocationCanBeReadAsync(new Code("abc"));

    [Fact]
    public async Task Create_StronglyTypedKeyWithSlash_Returns422AndSavesNothing() => await AssertRejectedAsync(new Code("a/b"));

    [Fact]
    public async Task Create_GeneratedStringKeyWithSlash_Returns422AndSavesNothing() => await AssertRejectedAsync<string>(null!);

    private static async Task AssertLocationCanBeReadAsync<TKey>(TKey key) where TKey : notnull
    {
        await using var host = await StartAsync<TKey>();

        var response = await host.Client.PostAsJsonAsync("/items", new Item<TKey> { Id = key });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var read = await host.Client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(key, (await read.Content.ReadFromJsonAsync<Item<TKey>>())!.Id);
    }

    private static async Task AssertRejectedAsync<TKey>(TKey key) where TKey : notnull
    {
        await using var host = await StartAsync<TKey>();

        var response = await host.Client.PostAsJsonAsync("/items", new Item<TKey> { Id = key });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("ERROR_KEY_NOT_ALLOWED", await response.Content.ReadAsStringAsync());
        await using var scope = host.App.Services.CreateAsyncScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<KeyContext<TKey>>().Items.ToListAsync());
    }

    private sealed record Host(WebApplication App, HttpClient Client, SqliteConnection Connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    private static async Task<Host> StartAsync<TKey>() where TKey : notnull
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<KeyContext<TKey>>(options => options.UseSqlite(connection));
        builder.Services.AddScoped<IValidator<Item<TKey>>>(_ => new InlineValidator<Item<TKey>>());
        var app = builder.Build();
        app.MapCrudEndpoints<Item<TKey>, TKey, Item<TKey>, Item<TKey>, Item<TKey>, KeyContext<TKey>>(
            "/items", "Items", "Items", item => item.Id, item => item, dto => dto, (_, _) => { });

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<KeyContext<TKey>>().Database.EnsureCreatedAsync();
        }

        await app.StartAsync();

        return new Host(app, app.GetTestClient(), connection);
    }
}
