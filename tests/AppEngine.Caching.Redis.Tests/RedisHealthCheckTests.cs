namespace AppEngine.Caching.Redis.Tests;

public sealed class RedisHealthCheckTests
{
    private const string Password = "s3cret-test-only";

    [Fact]
    public async Task UnreachableServer_IsDegradedWithoutThePassword()
    {
        await using var provider = Provider(("Redis:HealthCheckTimeoutSeconds", "1"));
        var health = provider.GetRequiredService<HealthCheckService>();

        // Due volte: il secondo controllo riusa la connessione del primo.
        await health.CheckHealthAsync();
        var report = await health.CheckHealthAsync();

        Assert.Equal(HealthStatus.Degraded, report.Status);
        var entry = report.Entries["redis"];
        Assert.Equal(HealthStatus.Degraded, entry.Status);
        Assert.DoesNotContain(Password, $"{entry.Description} {entry.Exception}");
    }

    [Fact]
    public void Timeout_ComesFromTheConfiguration()
    {
        using var provider = Provider(("Redis:HealthCheckTimeoutSeconds", "7"));

        var registration = Assert.Single(provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations);

        Assert.Equal("redis", registration.Name);
        Assert.Equal(HealthStatus.Degraded, registration.FailureStatus);
        Assert.Equal(TimeSpan.FromSeconds(7), registration.Timeout);
    }

    [Theory]
    [InlineData("Redis:HealthCheckTimeoutSeconds", "0")]
    [InlineData("Redis:HealthCheckTimeoutSeconds", "-1")]
    [InlineData("Redis:HealthCheckTimeoutSeconds", "4294968")]
    [InlineData("Redis:Host", null)]
    public void InvalidSettings_FailAtStartup(string key, string? value)
    {
        using var provider = Provider((key, value));

        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains(key, exception.Message);
        Assert.DoesNotContain(Password, exception.Message);
    }

    [Theory]
    [InlineData("30", 30_000)]
    [InlineData("4294967", int.MaxValue)]
    public void ClientTimeouts_DoNotCutTheCheckShort(string seconds, int expected)
    {
        using var provider = Provider(("Redis:HealthCheckTimeoutSeconds", seconds));

        var connection = RedisHealthCheck.Connection(provider);

        Assert.Equal(expected, connection.ConnectTimeout);
        Assert.Equal(expected, connection.AsyncTimeout);
    }

    [Fact]
    public void InvalidArguments_Throw()
    {
        var builder = new ServiceCollection().AddHealthChecks();

        Assert.Throws<ArgumentNullException>(() => RedisHealthCheckExtensions.AddEngineRedisCheck(null!));
        Assert.Throws<ArgumentException>(() => builder.AddEngineRedisCheck(" "));
    }

    [RealRedisFact]
    public async Task ReachableServer_IsHealthy()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEngineCaching(options => options.CacheKeyPrefix = "engine-test:").WithEngineRedis(RealRedisFactAttribute.Configuration());
        services.AddHealthChecks().AddEngineRedisCheck();
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.Equal(HealthStatus.Healthy, report.Status);
    }

    // La porta 1 non ha un server in ascolto: la connessione fallisce come con Redis fermo.
    private static ServiceProvider Provider(params (string Key, string? Value)[] changes)
    {
        var values = new Dictionary<string, string?>
        {
            ["Caching:CacheKeyPrefix"] = "app:",
            ["Caching:DefaultEntryOptions:Duration"] = "00:05:00",
            ["Redis:Host"] = "127.0.0.1",
            ["Redis:Port"] = "1",
            ["Redis:Password"] = Password,
        };

        foreach (var (key, value) in changes)
        {
            values[key] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEngineCaching(configuration).WithEngineRedis(configuration);
        services.AddHealthChecks().AddEngineRedisCheck();

        return services.BuildServiceProvider();
    }
}
