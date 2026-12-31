namespace AppEngine.Idempotency.Tests;

// Applicazione di prova con un'autenticazione finta: l'utente arriva nelle intestazioni X-User e X-Claim
internal sealed class TestApp : IAsyncDisposable
{
    public const string Key = "Idempotency-Key";

    private readonly WebApplication app;

    private TestApp(WebApplication app, Counter counter)
    {
        this.app = app;
        Counter = counter;
        Client = app.GetTestClient();
    }

    public Counter Counter { get; }

    public HttpClient Client { get; }

    public TestServer Server => app.GetTestServer();

    public static async Task<TestApp> StartAsync(
        Action<WebApplication, Counter>? map = null,
        Dictionary<string, string?>? settings = null,
        Action<IServiceCollection>? services = null,
        Action<WebApplication>? pipeline = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        if (settings is not null)
        {
            builder.Configuration.AddInMemoryCollection(settings);
        }

        builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("Test", null);
        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(TestApp).Assembly);
        services?.Invoke(builder.Services);
        builder.Services.AddEngineIdempotency(builder.Configuration);

        var app = builder.Build();
        if (pipeline is null)
        {
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseEngineIdempotency();
        }
        else
        {
            pipeline(app);
        }

        var counter = new Counter();
        app.MapPost("/orders", (HttpContext context) =>
        {
            var number = counter.Next();
            context.Response.Headers.SetCookie = $"order={number}";
            context.Response.Headers["X-Order-Number"] = $"{number}";
            return TypedResults.Created($"/orders/{number}", new { number });
        }).WithEngineIdempotency();
        map?.Invoke(app, counter);
        app.MapControllers();

        await app.StartAsync();

        return new TestApp(app, counter);
    }

    public async Task<HttpResponseMessage> PostAsync(
        string path = "/orders",
        string? key = "key-1",
        string body = "{\"item\":1}",
        string? user = "alice",
        string claim = "sub",
        CancellationToken cancellationToken = default,
        string? tenant = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        if (key is not null)
        {
            request.Headers.TryAddWithoutValidation(Key, key);
        }

        if (user is not null)
        {
            request.Headers.Add("X-User", user);
            request.Headers.Add("X-Claim", claim);
        }

        if (tenant is not null)
        {
            request.Headers.Add("X-Tenant", tenant);
        }

        return await Client.SendAsync(request, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.DisposeAsync();
    }
}

internal sealed class Counter
{
    private int value;

    public int Value => Volatile.Read(ref value);

    public int Next() => Interlocked.Increment(ref value);
}

internal sealed class HeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-User", out var user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity([new Claim(Request.Headers["X-Claim"].ToString(), user.ToString())], Scheme.Name);
        foreach (var tenant in Request.Headers["X-Tenant"])
        {
            identity.AddClaim(new Claim("tenant_id", tenant!));
        }

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
