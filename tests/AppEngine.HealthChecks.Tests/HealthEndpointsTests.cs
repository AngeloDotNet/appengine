namespace AppEngine.HealthChecks.Tests;

public sealed class HealthEndpointsTests
{
    private const string Secret = "Server=db01;Password=not-to-be-shown";
    // Chiave finta, della lunghezza minima ammessa
    private const string ApiKey = "test-key-test-key-test-key-test-";

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Without_checks_both_endpoints_are_healthy(string path)
    {
        await using var app = await StartAsync();

        var response = await app.GetTestClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_failing_check_affects_readiness_but_not_liveness()
    {
        await using var app = await StartAsync(checks: checks => checks.AddCheck("payments", () => throw new InvalidOperationException(Secret)));
        var client = app.GetTestClient();

        var ready = await client.GetAsync("/health/ready");
        var live = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        // Solo lo stato: né il nome del controllo né il messaggio dell'eccezione
        Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Fact]
    public async Task A_degraded_check_keeps_the_application_ready()
    {
        await using var app = await StartAsync(checks: checks => checks.AddCheck("cache", () => HealthCheckResult.Degraded(Secret)));

        var response = await app.GetTestClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Degraded", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("Data Source=:memory:", HttpStatusCode.OK)]
    [InlineData("Data Source=missing-folder/missing.db;Mode=ReadOnly", HttpStatusCode.ServiceUnavailable)]
    public async Task The_database_check_tells_whether_the_database_can_be_reached(string connectionString, HttpStatusCode expected)
    {
        await using var app = await StartAsync(
            services: services => services.AddDbContext<ShopContext>(options => options.UseSqlite(connectionString)),
            checks: checks => checks.AddEngineDatabaseCheck<ShopContext>());

        var response = await app.GetTestClient().GetAsync("/health/ready");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task The_database_timeout_comes_from_the_configuration()
    {
        await using var app = await StartAsync(
            new() { ["HealthChecks:DatabaseTimeoutSeconds"] = "2" },
            checks: checks => checks.AddEngineDatabaseCheck<ShopContext>("orders"));

        var registrations = app.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        Assert.Equal(TimeSpan.FromSeconds(2), Assert.Single(registrations).Timeout);
    }

    [Fact]
    public async Task The_paths_come_from_the_configuration()
    {
        await using var app = await StartAsync(new() { ["HealthChecks:LivePath"] = "/alive", ["HealthChecks:ReadyPath"] = "/ready" });
        var client = app.GetTestClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/alive")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/ready")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Theory]
    [InlineData("HealthChecks:LivePath", "health")]
    [InlineData("HealthChecks:ReadyPath", "")]
    [InlineData("HealthChecks:ReadyPath", "/{*path}")]
    [InlineData("HealthChecks:ReadyPath", "/HEALTH/live/")]
    [InlineData("HealthChecks:DatabaseTimeoutSeconds", "0")]
    [InlineData("HealthChecks:DatabaseTimeoutSeconds", "2147483647")]
    [InlineData("HealthChecks:ApiKey", "   ")]
    [InlineData("HealthChecks:ApiKey", "test-key-test-key-test-key-test")]
    [InlineData("HealthChecks:ApiKey", "a key with spaces long enough to pass")]
    [InlineData("HealthChecks:ApiKey", "test-key-test-key-test-key-test-\r\n")]
    [InlineData("HealthChecks:ApiKey", "una-chiave-lunga-abbastanza-con-à")]
    [InlineData("HealthChecks:ApiKeyHeader", "")]
    [InlineData("HealthChecks:ApiKeyHeader", "X Health")]
    [InlineData("HealthChecks:ApiKeyHeader", "X-Health:Key")]
    public async Task Invalid_settings_stop_the_startup(string key, string value)
        => await Assert.ThrowsAsync<OptionsValidationException>(() => StartAsync(new() { [key] = value }));

    // Con il solo AddHealthChecks la sezione non verrebbe letta e la chiave configurata sarebbe ignorata
    [Fact]
    public async Task Mapping_without_the_registration_stops_the_startup()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["HealthChecks:ApiKey"] = "test-key-test-key-test-key-test-key";
        builder.Services.AddHealthChecks();
        await using var app = builder.Build();

        var exception = Assert.Throws<InvalidOperationException>(() => app.MapEngineHealthChecks());

        Assert.Contains("AddEngineHealthChecks", exception.Message);
    }

    [Fact]
    public async Task An_unknown_setting_stops_the_startup()
        => await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(new() { ["HealthChecks:LivPath"] = "/alive" }));

    [Fact]
    public async Task The_endpoints_are_anonymous_even_when_everything_else_is_protected()
    {
        await using var app = await StartAsync(protectByDefault: true);

        var response = await app.GetTestClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task The_endpoints_can_be_protected_from_the_configuration(string path)
    {
        await using var app = await StartAsync(new() { ["HealthChecks:AllowAnonymous"] = "false" }, protectByDefault: true);

        var response = await app.GetTestClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task The_configuration_alone_protects_the_endpoints_without_a_fallback_policy(string path)
    {
        await using var app = await StartAsync(
            new() { ["HealthChecks:AllowAnonymous"] = "false" },
            services: services =>
            {
                services.AddAuthentication("none").AddScheme<AuthenticationSchemeOptions, NoUserHandler>("none", null);
                services.AddAuthorization();
            });

        var response = await app.GetTestClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-key")]
    [InlineData("test-key-test-key-test-key-test")]
    [InlineData(ApiKey + "and-more")]
    [InlineData("TEST-KEY-TEST-KEY-TEST-KEY-TEST-")]
    public async Task Readiness_refuses_a_missing_or_wrong_api_key_without_running_the_checks(string? sent)
    {
        var runs = 0;
        await using var app = await StartAsync(
            new() { ["HealthChecks:ApiKey"] = ApiKey },
            checks: checks => checks.AddCheck("counter", () =>
            {
                runs++;
                return HealthCheckResult.Healthy();
            }));

        var response = await GetAsync(app, "/health/ready", "X-Health-Key", sent is null ? [] : [sent]);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, runs);
    }

    [Fact]
    public async Task Readiness_refuses_a_repeated_api_key_header()
    {
        await using var app = await StartAsync(new() { ["HealthChecks:ApiKey"] = ApiKey });

        var response = await GetAsync(app, "/health/ready", "X-Health-Key", ApiKey, ApiKey);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null, "X-Health-Key")]
    [InlineData("X-Monitor-Key", "X-Monitor-Key")]
    public async Task Readiness_accepts_the_api_key_in_the_configured_header(string? configured, string header)
    {
        var settings = new Dictionary<string, string?> { ["HealthChecks:ApiKey"] = ApiKey };
        if (configured is not null)
        {
            settings["HealthChecks:ApiKeyHeader"] = configured;
        }

        await using var app = await StartAsync(settings, protectByDefault: true);

        var response = await GetAsync(app, "/health/ready", header, ApiKey);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Liveness_does_not_ask_for_the_api_key()
    {
        await using var app = await StartAsync(new() { ["HealthChecks:ApiKey"] = ApiKey });

        var response = await app.GetTestClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_empty_api_key_leaves_readiness_open()
    {
        await using var app = await StartAsync(new() { ["HealthChecks:ApiKey"] = "" });

        var response = await app.GetTestClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_api_key_does_not_replace_the_authenticated_user()
    {
        await using var app = await StartAsync(
            new() { ["HealthChecks:ApiKey"] = ApiKey, ["HealthChecks:AllowAnonymous"] = "false" },
            protectByDefault: true);

        var response = await GetAsync(app, "/health/ready", "X-Health-Key", ApiKey);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task A_policy_added_in_code_protects_the_endpoints(string path)
    {
        await using var app = await StartAsync(
            services: AddDenyingAuthorization,
            map: app => app.MapEngineHealthChecks().RequireAuthorization("Operations"));

        var response = await app.GetTestClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/internal/health/live")]
    [InlineData("/internal/health/ready")]
    public async Task The_authorization_of_a_parent_group_protects_the_endpoints(string path)
    {
        await using var app = await StartAsync(
            services: AddDenyingAuthorization,
            map: app => app.MapGroup("/internal").RequireAuthorization().MapEngineHealthChecks());

        var response = await app.GetTestClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task A_requirement_added_as_metadata_protects_the_endpoints(string path)
    {
        await using var app = await StartAsync(
            services: AddDenyingAuthorization,
            map: app => app.MapEngineHealthChecks().WithMetadata(new OperationsRequirement()));

        var response = await app.GetTestClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Output_caching_does_not_serve_readiness_to_callers_without_the_key()
    {
        await using var app = await StartAsync(
            new() { ["HealthChecks:ApiKey"] = ApiKey },
            services: services => services.AddOutputCache(options => options.AddBasePolicy(policy => policy.Expire(TimeSpan.FromMinutes(1)))),
            map: app =>
            {
                app.UseOutputCache();
                app.MapEngineHealthChecks();
            });

        var authorized = await GetAsync(app, "/health/ready", "X-Health-Key", ApiKey);
        var anonymous = await app.GetTestClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static void AddDenyingAuthorization(IServiceCollection services)
    {
        services.AddAuthentication("none").AddScheme<AuthenticationSchemeOptions, NoUserHandler>("none", null);
        services.AddAuthorizationBuilder().AddPolicy("Operations", policy => policy.RequireAuthenticatedUser());
    }

    private static async Task<HttpResponseMessage> GetAsync(WebApplication app, string path, string header, params string[] values)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        foreach (var value in values)
        {
            request.Headers.TryAddWithoutValidation(header, value);
        }

        return await app.GetTestClient().SendAsync(request);
    }

    private static async Task<WebApplication> StartAsync(
        Dictionary<string, string?>? settings = null,
        Action<IServiceCollection>? services = null,
        Action<IHealthChecksBuilder>? checks = null,
        bool protectByDefault = false,
        Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(settings ?? []);

        services?.Invoke(builder.Services);
        var healthChecks = builder.Services.AddEngineHealthChecks(builder.Configuration);
        checks?.Invoke(healthChecks);

        if (protectByDefault)
        {
            builder.Services.AddAuthentication("none").AddScheme<AuthenticationSchemeOptions, NoUserHandler>("none", null);
            builder.Services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        }

        var app = builder.Build();
        if (map is null)
        {
            app.MapEngineHealthChecks();
        }
        else
        {
            map(app);
        }

        await app.StartAsync();

        return app;
    }

    private sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options);

    private sealed class OperationsRequirement : Attribute, IAuthorizationRequirementData
    {
        public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new Microsoft.AspNetCore.Authorization.Infrastructure.DenyAnonymousAuthorizationRequirement()];
    }

    private sealed class NoUserHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
    }
}
