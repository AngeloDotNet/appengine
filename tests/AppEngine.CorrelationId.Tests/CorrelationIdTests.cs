namespace AppEngine.CorrelationId.Tests;

public sealed class CorrelationIdTests
{
    private const string Header = "X-Correlation-Id";

    [Theory]
    [InlineData("abc-123_DEF.4")]
    [InlineData("a")]
    public async Task ValidValue_IsKept(string sent)
    {
        await using var app = await StartAsync();

        var context = await SendAsync(app, Header, sent);

        Assert.Equal(sent, context.Response.Headers[Header]);
        Assert.Equal(sent, await ReadAsync(context));
    }

    [Fact]
    public async Task ValueOf128Characters_IsKept()
    {
        await using var app = await StartAsync();
        var sent = new string('a', 128);

        var context = await SendAsync(app, Header, sent);

        Assert.Equal(sent, context.Response.Headers[Header]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc\r\nSet-Cookie: a=b")]
    [InlineData("abc\n2026-01-01 fake log line")]
    [InlineData("with space")]
    [InlineData("a,b")]
    [InlineData("<script>")]
    [InlineData("../../etc")]
    [InlineData("città")]
    [InlineData("tab\there")]
    [InlineData("nul\0char")]
    public async Task InvalidValue_IsReplacedEverywhere(string sent)
    {
        await using var app = await StartAsync();

        var context = await SendAsync(app, Header, sent);

        AssertGenerated(context, await ReadAsync(context));
    }

    [Fact]
    public async Task ValueTooLong_IsReplaced()
    {
        await using var app = await StartAsync();

        var context = await SendAsync(app, Header, new string('a', 129));

        AssertGenerated(context, await ReadAsync(context));
    }

    [Fact]
    public async Task RepeatedHeader_IsReplaced()
    {
        await using var app = await StartAsync();

        var context = await SendAsync(app, Header, "first", "second");

        AssertGenerated(context, await ReadAsync(context));
    }

    [Fact]
    public async Task MissingHeader_GetsADifferentValueForEachRequest()
    {
        await using var app = await StartAsync();

        var first = await SendAsync(app, Header);
        var second = await SendAsync(app, Header);

        AssertGenerated(first, await ReadAsync(first));
        Assert.NotEqual(first.Response.Headers[Header], second.Response.Headers[Header]);
    }

    [Fact]
    public async Task HeaderName_ComesFromTheConfiguration()
    {
        await using var app = await StartAsync(("CorrelationId:HeaderName", "X-Request-Id"));

        var context = await SendAsync(app, "X-Request-Id", "abc");

        Assert.Equal("abc", context.Response.Headers["X-Request-Id"]);
        Assert.False(context.Response.Headers.ContainsKey(Header));
    }

    [Fact]
    public async Task ErrorResponse_KeepsTheHeader()
    {
        await using var app = await StartAsync();

        var context = await app.GetTestServer().SendAsync(request =>
        {
            request.Request.Path = "/error";
            request.Request.Headers[Header] = "abc";
        });

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("abc", context.Response.Headers[Header]);
    }

    [Fact]
    public async Task Logs_CarryTheCorrelationId()
    {
        var logs = new ScopeRecorder();
        await using var app = await StartAsync(logs);

        await SendAsync(app, Header, "abc");

        Assert.Contains(logs.Entries, entry => entry.Message == "handled" && entry.CorrelationId == "abc");
    }

    [Theory]
    [InlineData("")]
    [InlineData("X Correlation")]
    [InlineData("X-Id\r\nSet-Cookie")]
    public async Task InvalidHeaderName_FailsAtStartup(string name)
    {
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => StartAsync(("CorrelationId:HeaderName", name)));

        Assert.Contains("CorrelationId:HeaderName", exception.Message);
    }

    [Theory]
    [InlineData("Authorization")]
    [InlineData("authorization")]
    [InlineData("Cookie")]
    [InlineData("Set-Cookie")]
    [InlineData("Host")]
    [InlineData("Content-Length")]
    [InlineData("Content-Type")]
    [InlineData("Transfer-Encoding")]
    [InlineData("Connection")]
    public async Task ReservedHeaderName_FailsAtStartup(string name)
    {
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => StartAsync(("CorrelationId:HeaderName", name)));

        Assert.Contains("CorrelationId:HeaderName", exception.Message);
    }

    [Fact]
    public async Task UnknownKey_FailsAtStartup()
        => await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(("CorrelationId:Header", "typo")));

    [Fact]
    public async Task MiddlewareWithoutRegistration_FailsAtStartup()
    {
        await using var app = WebApplication.CreateBuilder().Build();

        var exception = Assert.Throws<InvalidOperationException>(() => app.UseEngineCorrelationId());

        Assert.Contains(nameof(CorrelationIdExtensions.AddEngineCorrelationId), exception.Message);
    }

    [Fact]
    public void WithoutTheMiddleware_ThereIsNoId()
        => Assert.Null(new DefaultHttpContext().GetCorrelationId());

    [Fact]
    public void NullArguments_Throw()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.Throws<ArgumentNullException>(() => CorrelationIdExtensions.AddEngineCorrelationId(null!, configuration));
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddEngineCorrelationId(null!));
        Assert.Throws<ArgumentNullException>(() => CorrelationIdExtensions.UseEngineCorrelationId(null!));
        Assert.Throws<ArgumentNullException>(() => CorrelationIdExtensions.GetCorrelationId(null!));
    }

    private static void AssertGenerated(HttpContext context, string seenByTheApplication)
    {
        var returned = context.Response.Headers[Header].ToString();

        Assert.Matches("^[0-9a-f]{32}$", returned);
        Assert.Equal(returned, seenByTheApplication);
    }

    // SendAsync del server di test accetta anche valori che un client HTTP rifiuterebbe di inviare
    private static Task<HttpContext> SendAsync(WebApplication app, string header, params string[] values)
        => app.GetTestServer().SendAsync(context =>
        {
            context.Request.Path = "/";
            if (values.Length > 0)
            {
                context.Request.Headers[header] = values;
            }
        });

    // Il corpo è il valore che l'applicazione vede sia nel contesto sia nell'intestazione della richiesta
    private static async Task<string> ReadAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Response.Body);

        return await reader.ReadToEndAsync();
    }

    private static Task<WebApplication> StartAsync(params (string Key, string Value)[] settings) => StartAsync(null, settings);

    private static async Task<WebApplication> StartAsync(ILoggerProvider? logs, params (string Key, string Value)[] settings)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        if (logs is not null)
        {
            builder.Logging.AddProvider(logs);
        }

        builder.Configuration.AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value));
        builder.Services.AddEngineCorrelationId(builder.Configuration);

        var app = builder.Build();
        app.UseEngineCorrelationId();
        app.UseExceptionHandler(errors => errors.Run(_ => Task.CompletedTask));
        app.MapGet("/", (HttpContext context, ILogger<CorrelationIdTests> logger) =>
        {
            logger.LogInformation("handled");
            var name = context.RequestServices.GetRequiredService<IOptions<CorrelationIdSettings>>().Value.HeaderName;
            var id = context.GetCorrelationId();

            return id == context.Request.Headers[name] ? id : "mismatch";
        });
        app.MapGet("/error", string () => throw new InvalidOperationException("boom"));
        await app.StartAsync();

        return app;
    }

    private sealed class ScopeRecorder : ILoggerProvider, ISupportExternalScope, ILogger
    {
        private IExternalScopeProvider scopes = new LoggerExternalScopeProvider();

        public ConcurrentQueue<(string Message, string? CorrelationId)> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => scopes = scopeProvider;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            string? correlationId = null;
            scopes.ForEachScope(
                (scope, _) =>
                {
                    if (scope is IEnumerable<KeyValuePair<string, object>> values)
                    {
                        correlationId = values.FirstOrDefault(value => value.Key == "CorrelationId").Value as string ?? correlationId;
                    }
                },
                state);
            Entries.Enqueue((formatter(state, exception), correlationId));
        }

        public void Dispose()
        {
        }
    }
}
