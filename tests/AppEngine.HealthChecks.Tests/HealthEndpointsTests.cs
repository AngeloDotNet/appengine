namespace AppEngine.HealthChecks.Tests;

public sealed class HealthEndpointsTests
{
    private const string Secret = "Server=db01;Password=not-to-be-shown";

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
    public async Task Invalid_settings_stop_the_startup(string key, string value)
        => await Assert.ThrowsAsync<OptionsValidationException>(() => StartAsync(new() { [key] = value }));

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

    private static async Task<WebApplication> StartAsync(
        Dictionary<string, string?>? settings = null,
        Action<IServiceCollection>? services = null,
        Action<IHealthChecksBuilder>? checks = null,
        bool protectByDefault = false)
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
        app.MapEngineHealthChecks();
        await app.StartAsync();

        return app;
    }

    private sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options);

    private sealed class NoUserHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
    }
}
