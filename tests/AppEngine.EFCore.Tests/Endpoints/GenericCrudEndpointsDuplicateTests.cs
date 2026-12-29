using System.Data.Common;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppEngine.EFCore.Tests.Endpoints;

/// <summary>
/// Test della risposta del CRUD generico a un duplicato di chiave o di indice unico.
/// </summary>
public sealed class GenericCrudEndpointsDuplicateTests : IAsyncLifetime
{
    public sealed class Product
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public int Stock { get; set; }
    }

    public sealed class AuditRow
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
    }

    private sealed class ProductContext(DbContextOptions<ProductContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>(product =>
            {
                product.HasIndex(p => p.Code).IsUnique();
                product.ToTable(table => table.HasCheckConstraint("CK_Stock", "Stock >= 0"));
            });
            modelBuilder.Entity<AuditRow>().HasIndex(a => a.Code).IsUnique();
        }
    }

    // Al posto del database: lancia l'errore che darebbe il motore scelto dal test
    private sealed class FailingSave : SaveChangesInterceptor
    {
        public DbException? Error { get; set; }

        // Simula un interceptor che scrive una riga di audit con un valore unico già presente
        public bool AddCollidingAudit { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (AddCollidingAudit)
            {
                eventData.Context!.Add(new AuditRow { Code = "used" });
            }

            return Error is null ? new(result) : throw new DbUpdateException("fake", Error);
        }
    }

    private sealed class PostgresError(string sqlState) : DbException("fake")
    {
        public override string SqlState { get; } = sqlState;
    }

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly FailingSave failingSave = new();
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<ProductContext>(options => options.UseSqlite(connection).AddInterceptors(failingSave));
        builder.Services.TryAddScoped<IValidator<Product>>(_ => new InlineValidator<Product>());
        app = builder.Build();
        app.MapCrudEndpoints<Product, int, Product, Product, Product, ProductContext>("/products", "Products", "Products",
            p => p.Id, p => p, dto => dto, (p, dto) =>
            {
                p.Code = dto.Code;
                p.Stock = dto.Stock;
            });

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProductContext>();
            await db.Database.EnsureCreatedAsync();
            db.AddRange(new Product { Id = 1, Code = "a" }, new Product { Id = 2, Code = "b" });
            db.Add(new AuditRow { Code = "used" });
            await db.SaveChangesAsync();
        }

        await app.StartAsync();
        client = app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        await app.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Theory]
    [InlineData(1, "new")]
    [InlineData(3, "a")]
    public async Task Create_DuplicateKeyOrUniqueValue_Returns409(int id, string code) =>
        await AssertAlreadyExistsAsync(await client.PostAsJsonAsync("/products", new Product { Id = id, Code = code }));

    [Fact]
    public async Task Update_DuplicateUniqueValue_Returns409() =>
        await AssertAlreadyExistsAsync(await client.PutAsJsonAsync("/products/2", new Product { Code = "a" }));

    [Fact]
    public async Task Create_PostgreSqlUniqueViolation_Returns409()
    {
        failingSave.Error = new PostgresError("23505");

        await AssertAlreadyExistsAsync(await client.PostAsJsonAsync("/products", new Product { Id = 3, Code = "c" }));
    }

    [Theory]
    [InlineData(2601)]
    [InlineData(2627)]
    public async Task Create_SqlServerUniqueViolation_Returns409(int number)
    {
        failingSave.Error = new SqlException(number);

        await AssertAlreadyExistsAsync(await client.PostAsJsonAsync("/products", new Product { Id = 3, Code = "c" }));
    }

    // Gli altri errori di salvataggio restano gestiti dall'applicazione: qui arrivano al chiamante come eccezione
    [Fact]
    public async Task Create_OtherConstraintViolation_IsNotTurnedInto409()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => client.PostAsJsonAsync("/products", new Product { Id = 3, Code = "c", Stock = -1 }));

        failingSave.Error = new PostgresError("23503");
        await Assert.ThrowsAsync<DbUpdateException>(() => client.PostAsJsonAsync("/products", new Product { Id = 4, Code = "d" }));
    }

    // Il duplicato di un'altra entità non significa che il prodotto esiste già
    [Fact]
    public async Task Create_UniqueViolationOfAnotherEntity_IsNotTurnedInto409()
    {
        failingSave.AddCollidingAudit = true;

        await Assert.ThrowsAsync<DbUpdateException>(() => client.PostAsJsonAsync("/products", new Product { Id = 3, Code = "c" }));
    }

    [Fact]
    public async Task Delete_UniqueViolation_IsNotTurnedInto409()
    {
        failingSave.Error = new PostgresError("23505");

        await Assert.ThrowsAsync<DbUpdateException>(() => client.DeleteAsync("/products/1"));
    }

    // Il 422 dichiarato resta quello della validazione, con gli errori per campo
    [Fact]
    public void Create_Endpoint_Declares422WithValidationErrors()
    {
        var create = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .Single(endpoint => endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == "Products_Create");

        var declared = create.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>()
            .Last(response => response.StatusCode == StatusCodes.Status422UnprocessableEntity);

        Assert.Equal(typeof(HttpValidationProblemDetails), declared.Type);
    }

    [Fact]
    public void Create_Endpoint_Declares409()
    {
        var create = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .Single(endpoint => endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == "Products_Create");

        Assert.Contains(create.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            response => response.StatusCode == StatusCodes.Status409Conflict);
    }

    private static async Task AssertAlreadyExistsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ERROR_PRODUCT_ALREADY_EXISTS", body);
        Assert.DoesNotContain("constraint", body, StringComparison.OrdinalIgnoreCase);
    }
}
