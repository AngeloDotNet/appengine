namespace AppEngine.IntegrationTests;

/// <summary>
/// Applicazione di prova composta come quella di un consumatore del metapacchetto.
/// </summary>
internal sealed class Application : IAsyncDisposable
{
    private readonly SqliteConnection connection;
    private readonly WebApplication app;

    private Application(SqliteConnection connection, WebApplication app)
    {
        this.connection = connection;
        this.app = app;
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }

    public static async Task<Application> StartAsync(string environment = "Production", int permitLimit = 1000)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:DefaultScheme"] = "Bearer",
            ["Jwt:JwtBearer:SecurityKey"] = "integration-tests-key-of-at-least-32-bytes",
            ["Jwt:JwtBearer:Issuers:0"] = "tests",
            ["Jwt:JwtBearer:Audiences:0"] = "tests",
            ["Jwt:JwtBearer:ExpirationTime"] = "00:05:00"
        });

        var services = builder.Services;
        services.AddSimpleAuthentication(builder.Configuration, "Jwt");
        services.AddDefaultProblemDetails();
        services.AddDefaultExceptionHandler();
        services.AddDefaultRateLimiting(options => options.AuthenticatedPermitLimit = permitLimit);
        services.AddMultiTenancy<string>();
        services.AddDbContext<NotesContext>((provider, options) => options.UseSqlite(connection)
            .AddInterceptors(provider.GetRequiredService<TenantSaveChangesInterceptor<string>>()));
        services.AddScoped<IValidator<NoteInput>, NoteInputValidator>();
        services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), []);

        var app = builder.Build();
        app.UseSecurityHeaders();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();
        app.MapOpenApiExposure();

        var secured = app.MapGroup("").RequireAuthorization();
        secured.MapCrudEndpoints<Note, int, NoteDto, NoteInput, NoteInput, NotesContext>("/notes", "Notes", "Notes",
            note => note.Id,
            note => new NoteDto(note.Id, note.Text, note.TenantId),
            input => new Note { Text = input.Text },
            (note, input) => note.Text = input.Text);
        app.MapGet("/boom", string () => throw new InvalidOperationException("internal detail"));

        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<NotesContext>().Database.EnsureCreatedAsync();
        }

        await app.StartAsync();

        return new Application(connection, app);
    }

    public async Task<string> TokenAsync(string user, string? tenant)
    {
        var tokens = app.Services.GetRequiredService<IJwtBearerService>();

        return await tokens.CreateTokenAsync(user, tenant is null ? null : [new Claim("tenant_id", tenant)]);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token = null, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await Client.SendAsync(request);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.DisposeAsync();
        await connection.DisposeAsync();
    }
}

internal sealed record NoteInput(string Text);

internal sealed record NoteDto(int Id, string Text, string TenantId);

internal sealed class NoteInputValidator : AbstractValidator<NoteInput>
{
    public NoteInputValidator() => RuleFor(input => input.Text).NotEmpty().MaximumLength(50);
}

internal sealed class Note : ITenantEntity<string>
{
    public int Id { get; set; }

    public string TenantId { get; set; } = "";

    public string Text { get; set; } = "";
}

internal sealed class NotesContext(DbContextOptions<NotesContext> options, ICurrentTenant<string> tenant)
    : DbContext(options), ITenantContext<string>
{
    public ICurrentTenant<string> CurrentTenant => tenant;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Note>();
        modelBuilder.ApplyTenantQueryFilter<string>(this);
    }
}
