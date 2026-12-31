namespace AppEngine.EFCore.Tests.Endpoints;

public class GenericCrudEndpointsKeyTests
{
    private sealed class OrderLine
    {
        public int OrderId { get; set; }
        public int Line { get; set; }
    }

    private sealed class CompositeKeyContext(DbContextOptions<CompositeKeyContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<OrderLine>().HasKey(x => new { x.OrderId, x.Line });
    }

    public sealed class Country
    {
        public string Id { get; set; } = string.Empty;
    }

    private sealed class AuditRow
    {
        public string Text { get; set; } = string.Empty;
    }

    private sealed class Unmapped
    {
        public int Id { get; set; }
    }

    private sealed class CountryContext(DbContextOptions<CountryContext> options) : DbContext(options)
    {
        public DbSet<Country> Countries => Set<Country>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<AuditRow>().HasNoKey();
    }

    private sealed class GeneratedKeyContext(DbContextOptions<GeneratedKeyContext> options) : DbContext(options)
    {
        public DbSet<Country> Countries => Set<Country>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<Country>().Property(x => x.Id).HasValueGenerator<CountryKeyGenerator>().ValueGeneratedOnAdd().HasSentinel("");
    }

    private sealed class CountryKeyGenerator : Microsoft.EntityFrameworkCore.ValueGeneration.ValueGenerator<string>
    {
        public override bool GeneratesTemporaryValues => false;

        public override string Next(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry) => "generated";
    }

    private sealed class AsyncOnlyDependency : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class DependentContext : DbContext
    {
        public DependentContext(DbContextOptions<DependentContext> options, AsyncOnlyDependency dependency) : base(options) =>
            ArgumentNullException.ThrowIfNull(dependency);

        public DbSet<Country> Countries => Set<Country>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("/api/v1")]
    public async Task MapCrudEndpoints_CompositeKey_FailsAtStartup(string groupPrefix)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddDbContext<CompositeKeyContext>(options => options.UseSqlite("DataSource=:memory:"));
        await using var app = builder.Build();
        var routes = app.MapGroup(groupPrefix);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            routes.MapCrudEndpoints<OrderLine, int, OrderLine, OrderLine, OrderLine, CompositeKeyContext>(
                "/order-lines", "OrderLines", "OrderLines",
                e => e.OrderId,
                e => e,
                d => d,
                (_, _) => { }));

        Assert.Contains(nameof(OrderLine), exception.Message);
        Assert.Contains("OrderId, Line", exception.Message);
    }

    [Fact]
    public async Task MapCrudEndpoints_EntityNotInModel_FailsAtStartup()
    {
        await using var app = BuildCountryApp();

        var exception = Assert.Throws<InvalidOperationException>(() => MapCrud<Unmapped, int, CountryContext>(app, e => e.Id));

        Assert.Contains(nameof(Unmapped), exception.Message);
    }

    [Fact]
    public async Task MapCrudEndpoints_EntityWithoutKey_FailsAtStartup()
    {
        await using var app = BuildCountryApp();

        var exception = Assert.Throws<InvalidOperationException>(() => MapCrud<AuditRow, string, CountryContext>(app, e => e.Text));

        Assert.Contains(nameof(AuditRow), exception.Message);
    }

    [Fact]
    public async Task MapCrudEndpoints_KeyOfAnotherType_FailsAtStartup()
    {
        await using var app = BuildCountryApp();

        var exception = Assert.Throws<InvalidOperationException>(() => MapCrud<Country, int, CountryContext>(app, _ => 0));

        Assert.Contains(nameof(Country), exception.Message);
        Assert.Contains(nameof(String), exception.Message);
        Assert.Contains(nameof(Int32), exception.Message);
    }

    [Fact]
    public async Task MapCrudEndpoints_ContextWithAsyncOnlyDisposableDependency_IsMapped()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<AsyncOnlyDependency>();
        builder.Services.AddDbContext<DependentContext>(options => options.UseSqlite("DataSource=:memory:"));
        await using var app = builder.Build();

        var group = MapCrud<Country, string, DependentContext>(app, e => e.Id);

        Assert.NotNull(group);
    }

    [Theory]
    [InlineData("it", "it")]
    [InlineData("a#b", "a%23b")]
    [InlineData("a?b=1", "a%3Fb%3D1")]
    [InlineData("two words", "two%20words")]
    [InlineData("città", "citt%C3%A0")]
    public async Task Create_StringKey_LocationIsEncodedAndPointsToTheNewResource(string key, string encodedKey)
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<CountryContext>(options => options.UseSqlite(connection));
        builder.Services.AddScoped<IValidator<Country>>(_ => new InlineValidator<Country>());
        await using var app = builder.Build();
        MapCrud<Country, string, CountryContext>(app, e => e.Id);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<CountryContext>().Database.EnsureCreatedAsync();
        }

        await app.StartAsync();
        using var client = app.GetTestClient();

        var response = await client.PostAsJsonAsync("/items", new Country { Id = key });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/items/{encodedKey}", response.Headers.Location!.OriginalString);
        var created = await client.GetFromJsonAsync<Country>(response.Headers.Location);
        Assert.Equal(key, created!.Id);
    }

    // Una chiave con "/", vuota o fatta di soli punti non si potrebbe poi leggere, modificare né cancellare: non va creata
    [Theory]
    [InlineData("a/b")]
    [InlineData("/")]
    [InlineData("../x")]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    public async Task Create_UnaddressableStringKey_Returns422AndSavesNothing(string key)
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<CountryContext>(options => options.UseSqlite(connection));
        builder.Services.AddScoped<IValidator<Country>>(_ => new InlineValidator<Country>());
        await using var app = builder.Build();
        MapCrud<Country, string, CountryContext>(app, e => e.Id);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CountryContext>();
        await db.Database.EnsureCreatedAsync();

        await app.StartAsync();
        using var client = app.GetTestClient();

        var response = await client.PostAsJsonAsync("/items", new Country { Id = key });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal("ERROR_KEY_NOT_ALLOWED", problem!.Title);
        Assert.Equal(["ERROR_KEY_NOT_ALLOWED"], problem.Errors["Id"]);
        Assert.Empty(await db.Countries.ToListAsync());
    }

    [Fact]
    public async Task Create_UnaddressableKey_WithListFormat_ReturnsAListOfErrors()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<CountryContext>(options => options.UseSqlite(connection));
        builder.Services.AddScoped<IValidator<Country>>(_ => new InlineValidator<Country>());
        builder.Services.Configure<AppEngine.Validations.Options.ValidationOptions>(options =>
            options.ErrorResponseFormat = AppEngine.Validations.Validation.ErrorResponseFormat.List);
        await using var app = builder.Build();
        MapCrud<Country, string, CountryContext>(app, e => e.Id);
        await app.StartAsync();
        using var client = app.GetTestClient();

        var response = await client.PostAsJsonAsync("/items", new Country { Id = "a/b" });

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var error = Assert.Single(problem.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("Id", error.GetProperty("name").GetString());
        Assert.Equal("ERROR_KEY_NOT_ALLOWED", error.GetProperty("message").GetString());
    }

    // La chiave vuota non va rifiutata quando è EF a generarla
    [Fact]
    public async Task Create_EmptyStringKeyGeneratedOnAdd_IsCreated()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<GeneratedKeyContext>(options => options.UseSqlite(connection));
        builder.Services.AddScoped<IValidator<Country>>(_ => new InlineValidator<Country>());
        await using var app = builder.Build();
        MapCrud<Country, string, GeneratedKeyContext>(app, e => e.Id);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<GeneratedKeyContext>().Database.EnsureCreatedAsync();
        }

        await app.StartAsync();
        using var client = app.GetTestClient();

        var response = await client.PostAsJsonAsync("/items", new Country { Id = "" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/items/generated", response.Headers.Location!.OriginalString);
    }

    private static WebApplication BuildCountryApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddDbContext<CountryContext>(options => options.UseSqlite("DataSource=:memory:"));
        return builder.Build();
    }

    private static RouteGroupBuilder MapCrud<TEntity, TKey, TContext>(WebApplication app, Func<TEntity, TKey> idSelector)
        where TEntity : class where TKey : notnull where TContext : DbContext =>
        app.MapCrudEndpoints<TEntity, TKey, TEntity, TEntity, TEntity, TContext>("/items", "Items", "Items", idSelector, e => e, d => d, (_, _) => { });
}
