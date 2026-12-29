namespace AppEngine.EFCore.Tests.Endpoints;

public class GenericCrudEndpointsConcurrencyTests : IAsyncLifetime
{
    public sealed record DocumentDto(int Id, string Title);

    public sealed record DocumentInput(string? Title);

    public sealed class Document
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public Guid Version { get; set; }
    }

    // Token in shadow property, come xmin di PostgreSQL
    public sealed class Note
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    public sealed class Draft : ISoftDelete
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public Guid Version { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string? DeletedBy { get; set; }
    }

    public sealed class Label
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    // Il database restituisce la data senza Kind=Utc: in memoria e riletta si scrivono in modo diverso
    public sealed class Dated
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
    }

    // Tipo senza proprietà pubbliche: la versione si vede solo attraverso il value converter
    public sealed record RowStamp
    {
        private readonly Guid value;

        public RowStamp(Guid value) => this.value = value;

        public Guid ToGuid() => value;
    }

    public sealed class Wrapped
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public RowStamp Stamp { get; set; } = new(Guid.Empty);
    }

    private sealed class VersionedContext(DbContextOptions<VersionedContext> options) : DbContext(options)
    {
        public DbSet<Document> Documents => Set<Document>();
        public DbSet<Note> Notes => Set<Note>();
        public DbSet<Draft> Drafts => Set<Draft>();
        public DbSet<Label> Labels => Set<Label>();
        public DbSet<Dated> Dated => Set<Dated>();
        public DbSet<Wrapped> Wrapped => Set<Wrapped>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Document>().Property(x => x.Version).IsConcurrencyToken();
            modelBuilder.Entity<Draft>().Property(x => x.Version).IsConcurrencyToken();
            modelBuilder.Entity<Note>().Property<Guid>("Stamp").IsConcurrencyToken();
            modelBuilder.Entity<Dated>().Property(x => x.UpdatedAt).IsConcurrencyToken();
            modelBuilder.Entity<Wrapped>().Property(x => x.Stamp).HasConversion(v => v.ToGuid(), v => new RowStamp(v)).IsConcurrencyToken();
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            foreach (var entry in ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified))
            {
                var token = entry.Metadata.GetProperties().SingleOrDefault(p => p.IsConcurrencyToken);

                if (token is not null)
                {
                    entry.Property(token.Name).CurrentValue = token.ClrType == typeof(DateTime) ? DateTime.UtcNow
                        : token.ClrType == typeof(RowStamp) ? new RowStamp(Guid.NewGuid())
                        : Guid.NewGuid();
                }
            }

            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
    }

    // Simula un'altra richiesta che scrive tra la lettura e il salvataggio
    private sealed class ConcurrentWriter : SaveChangesInterceptor
    {
        public Func<Task>? BeforeSave { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var write = BeforeSave;
            BeforeSave = null;

            if (write is not null)
            {
                await write();
            }

            return result;
        }
    }

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly ConcurrentWriter concurrentWriter = new();
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<VersionedContext>(options => options.UseSqlite(connection)
            .AddInterceptors(concurrentWriter, new SoftDeleteInterceptor(new FakeCurrentUser("tester"))));
        builder.Services.AddScoped<IValidator<DocumentInput>>(_ => new InlineValidator<DocumentInput>());
        app = builder.Build();
        Map<Document>("/documents", "Documents", e => e.Id, e => e.Title, (e, title) => e.Title = title);
        Map<Note>("/notes", "Notes", e => e.Id, e => e.Title, (e, title) => e.Title = title);
        Map<Draft>("/drafts", "Drafts", e => e.Id, e => e.Title, (e, title) => e.Title = title);
        Map<Label>("/labels", "Labels", e => e.Id, e => e.Title, (e, title) => e.Title = title);
        Map<Dated>("/dated", "Dated", e => e.Id, e => e.Title, (e, title) => e.Title = title);
        Map<Wrapped>("/wrapped", "Wrapped", e => e.Id, e => e.Title, (e, title) => e.Title = title);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<VersionedContext>().Database.EnsureCreatedAsync();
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

    private void Map<TEntity>(string prefix, string name, Func<TEntity, int> id, Func<TEntity, string> title, Action<TEntity, string> setTitle)
        where TEntity : class, new() =>
        app.MapCrudEndpoints<TEntity, int, DocumentDto, DocumentInput, DocumentInput, VersionedContext>(prefix, name, name, id,
            e => new DocumentDto(id(e), title(e)),
            d =>
            {
                var entity = new TEntity();
                setTitle(entity, d.Title ?? string.Empty);
                return entity;
            },
            (e, d) => setTitle(e, d.Title ?? string.Empty));

    private async Task<(string Url, string? ETag)> CreateAsync(string collection)
    {
        var response = await client.PostAsJsonAsync(collection, new DocumentInput("first"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (response.Headers.Location!.OriginalString, response.Headers.ETag?.ToString());
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? ifMatch, string title = "changed")
    {
        var request = new HttpRequestMessage(method, url);

        if (ifMatch is not null)
        {
            Assert.True(request.Headers.TryAddWithoutValidation("If-Match", ifMatch));
        }

        if (method == HttpMethod.Put)
        {
            request.Content = JsonContent.Create(new DocumentInput(title));
        }

        return client.SendAsync(request);
    }

    private async Task<string> TitleAsync(string url) => (await client.GetFromJsonAsync<DocumentDto>(url))!.Title;

    private Task OverwriteAsync(string collection)
    {
        var options = new DbContextOptionsBuilder<VersionedContext>().UseSqlite(connection).Options;

        return WriteAsync();

        async Task WriteAsync()
        {
            await using var other = new VersionedContext(options);

            if (collection == "/drafts")
            {
                (await other.Drafts.SingleAsync()).Title = "other";
            }
            else
            {
                (await other.Documents.SingleAsync()).Title = "other";
            }

            await other.SaveChangesAsync();
        }
    }

    [Theory]
    [InlineData("/documents")]
    [InlineData("/notes")]
    [InlineData("/drafts")]
    [InlineData("/dated")]
    [InlineData("/wrapped")]
    public async Task ETag_IsStrongStableAndChangesWithTheVersion(string collection)
    {
        var (url, created) = await CreateAsync(collection);

        var first = (await client.GetAsync(url)).Headers.ETag;
        var second = (await client.GetAsync(url)).Headers.ETag;
        var put = await SendAsync(HttpMethod.Put, url, created);
        var after = (await client.GetAsync(url)).Headers.ETag;

        Assert.False(first!.IsWeak);
        Assert.Equal(created, first.ToString());
        Assert.Equal(first, second);
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        Assert.Equal(after, put.Headers.ETag);
        Assert.NotEqual(first, after);
    }

    [Theory]
    [InlineData("/documents", "PUT")]
    [InlineData("/documents", "DELETE")]
    [InlineData("/notes", "PUT")]
    [InlineData("/drafts", "DELETE")]
    [InlineData("/dated", "PUT")]
    [InlineData("/wrapped", "PUT")]
    public async Task StaleIfMatch_Returns412AndKeepsTheFirstChange(string collection, string method)
    {
        var (url, etag) = await CreateAsync(collection);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Put, url, etag, "winner")).StatusCode);

        var response = await SendAsync(new HttpMethod(method), url, etag, "loser");

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ERROR_PRECONDITION_FAILED", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("winner", await TitleAsync(url));
    }

    [Theory]
    [InlineData("\"abc\"")]
    [InlineData("abc")]
    [InlineData("W/{etag}")]
    [InlineData("\"'; DROP TABLE Documents;--\"")]
    [InlineData("<script>x</script>")]
    public async Task HostileIfMatch_Returns412AndChangesNothing(string header)
    {
        var (url, etag) = await CreateAsync("/documents");

        var response = await SendAsync(HttpMethod.Put, url, header.Replace("{etag}", etag, StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
        Assert.Equal("first", await TitleAsync(url));
    }

    [Fact]
    public async Task EmptyIfMatch_Returns412AndChangesNothing()
    {
        var (url, _) = await CreateAsync("/documents");

        // HttpClient scarta gli header vuoti: la richiesta si costruisce lato server
        var response = await app.GetTestServer().SendAsync(context =>
        {
            context.Request.Method = HttpMethod.Delete.Method;
            context.Request.Path = url;
            context.Request.Headers.IfMatch = string.Empty;
        });

        Assert.Equal(StatusCodes.Status412PreconditionFailed, response.Response.StatusCode);
        Assert.Equal("first", await TitleAsync(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("*")]
    [InlineData("\"old\", {etag}")]
    public async Task SatisfiedOrMissingIfMatch_Updates(string? header)
    {
        var (url, etag) = await CreateAsync("/documents");

        var response = await SendAsync(HttpMethod.Put, url, header?.Replace("{etag}", etag, StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("changed", await TitleAsync(url));
    }

    [Theory]
    [InlineData("/documents", "PUT")]
    [InlineData("/documents", "DELETE")]
    [InlineData("/drafts", "PUT")]
    [InlineData("/drafts", "DELETE")]
    public async Task OverlappingSaves_SecondOneReturns409(string collection, string method)
    {
        var (url, etag) = await CreateAsync(collection);
        concurrentWriter.BeforeSave = () => OverwriteAsync(collection);

        var response = await SendAsync(new HttpMethod(method), url, etag);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ERROR_CONCURRENCY_CONFLICT", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("other", await TitleAsync(url));
    }

    [Fact]
    public async Task EntityWithoutToken_HasNoETagAndNoSpecificIfMatchMatches()
    {
        var (url, created) = await CreateAsync("/labels");

        var get = await client.GetAsync(url);
        var specific = await SendAsync(HttpMethod.Put, url, "\"abc\"");
        var any = await SendAsync(HttpMethod.Put, url, "*");

        Assert.Null(created);
        Assert.Null(get.Headers.ETag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, specific.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, any.StatusCode);
    }

    [Fact]
    public async Task MissingEntityWithIfMatch_Returns404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, "/documents/999", "\"abc\"")).StatusCode);

    [Theory]
    [InlineData("Documents_Update")]
    [InlineData("Documents_Delete")]
    public void OpenApiMetadata_DeclaresConflictAndPreconditionFailed(string endpointName)
    {
        var endpoint = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Single(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == endpointName);
        var statusCodes = endpoint.Metadata.GetOrderedMetadata<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>()
            .Select(m => m.StatusCode).ToList();

        Assert.Contains(StatusCodes.Status409Conflict, statusCodes);
        Assert.Contains(StatusCodes.Status412PreconditionFailed, statusCodes);
    }
}
