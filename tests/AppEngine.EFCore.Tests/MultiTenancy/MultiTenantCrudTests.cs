namespace AppEngine.EFCore.Tests.MultiTenancy;

public sealed class MultiTenantCrudTests : IAsyncLifetime
{
    private const string TenantA = "tenant-a";
    private const string TenantB = "tenant-b";

    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddMultiTenancy<string>();
        builder.Services.AddDbContext<NotesContext>((provider, options) => options.UseSqlite(connection)
            .AddInterceptors(provider.GetRequiredService<TenantSaveChangesInterceptor<string>>()));
        builder.Services.AddScoped<IValidator<NoteInput>>(_ => new InlineValidator<NoteInput>());

        app = builder.Build();

        // Autenticazione di prova: il tenant arriva da un header e diventa il claim dell'utente
        app.Use((context, next) =>
        {
            if (context.Request.Headers.TryGetValue("X-Tenant", out var tenant))
            {
                context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant_id", tenant.ToString())], "test"));
            }

            return next(context);
        });

        app.MapCrudEndpoints<Note, int, Note, NoteInput, NoteInput, NotesContext>("/notes", "Notes", "Notes",
            note => note.Id,
            note => note,
            input => new Note { Text = input.Text, TenantId = input.TenantId ?? "" },
            (note, input) =>
            {
                note.Text = input.Text;
                note.TenantId = input.TenantId ?? note.TenantId;
            });

        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<NotesContext>().Database.EnsureCreatedAsync();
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

    [Fact]
    public async Task Create_AssignsTheTenantOfTheUser()
    {
        var response = await SendAsync(HttpMethod.Post, "/notes", TenantA, new NoteInput("mine", null));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(TenantA, (await response.Content.ReadFromJsonAsync<Note>())!.TenantId);
        Assert.Null(response.Headers.ETag);
    }

    [Theory]
    [InlineData(TenantA, TenantB)]
    [InlineData(null, null)]
    [InlineData(null, TenantA)]
    public async Task Create_NotAllowed_IsForbidden(string? user, string? requested)
    {
        var response = await SendAsync(HttpMethod.Post, "/notes", user, new NoteInput("forged", requested));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OtherTenant_CannotReadChangeOrDelete()
    {
        var url = await CreateNoteAsync(TenantA);

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, url, TenantB)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, url, TenantB, new NoteInput("x", null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Delete, url, TenantB)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, url, null)).StatusCode);

        var list = await (await SendAsync(HttpMethod.Get, "/notes", TenantB)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Update_MovingToAnotherTenant_IsForbidden()
    {
        var url = await CreateNoteAsync(TenantA);

        var response = await SendAsync(HttpMethod.Put, url, TenantA, new NoteInput("moved", TenantB));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OwnTenant_CanUpdateAndDelete()
    {
        var url = await CreateNoteAsync(TenantA);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Put, url, TenantA, new NoteInput("new", null))).StatusCode);
        Assert.Null((await SendAsync(HttpMethod.Get, url, TenantA)).Headers.ETag);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, url, TenantA)).StatusCode);
    }

    private async Task<string> CreateNoteAsync(string tenant)
    {
        var response = await SendAsync(HttpMethod.Post, "/notes", tenant, new NoteInput("note", null));
        response.EnsureSuccessStatusCode();

        return response.Headers.Location!.OriginalString;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? tenant, NoteInput? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (tenant is not null)
        {
            request.Headers.Add("X-Tenant", tenant);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    public sealed record NoteInput(string Text, string? TenantId);

    public sealed class Note : ITenantEntity<string>
    {
        public int Id { get; set; }

        public string TenantId { get; set; } = "";

        public string Text { get; set; } = "";
    }

    private sealed class NotesContext(DbContextOptions<NotesContext> options, ICurrentTenant<string> tenant)
        : DbContext(options), ITenantContext<string>
    {
        public ICurrentTenant<string> CurrentTenant => tenant;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Note>();
            modelBuilder.ApplyTenantQueryFilter<string>(this);
        }
    }
}
