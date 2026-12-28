namespace AppEngine.Caching.Redis.Tests;

public sealed class RedisCachingExtensionsTests
{
    private const string Password = "s3cret-test-only";

    [Fact]
    public void WithEngineRedis_AttachesBothLevelsOnlyToItsCache()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Configuration()).WithEngineRedis(Configuration());
        services.AddEngineCaching("local", options =>
        {
            options.CacheKeyPrefix = "local:";
            options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(1);
        });
        using var provider = services.BuildServiceProvider();

        var cache = provider.GetRequiredService<IFusionCache>();
        var local = provider.GetRequiredKeyedService<IFusionCache>("local");

        Assert.True(cache.HasDistributedCache);
        Assert.True(cache.HasBackplane);
        Assert.False(local.HasDistributedCache);
        Assert.False(local.HasBackplane);
        Assert.Null(provider.GetService<IDistributedCache>());
    }

    [Theory]
    [InlineData(null, "app:")]
    [InlineData("custom", "custom")]
    public void BackplaneChannel_IsThePrefixUnlessConfigured(string? configured, string expected)
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Configuration(("Caching:BackplaneChannelPrefix", configured))).WithEngineRedis(Configuration());
        using var provider = services.BuildServiceProvider();

        Assert.Equal(expected, provider.GetRequiredService<IOptions<FusionCacheOptions>>().Value.BackplaneChannelPrefix);
    }

    [Fact]
    public void Connection_UsesPasswordTlsAndDoesNotAbortStartup()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Configuration()).WithEngineRedis(Configuration(("Redis:UseTls", "true"), ("Redis:Port", "6380")));
        using var provider = services.BuildServiceProvider();

        var connection = RedisCachingExtensions.Connection(provider);

        Assert.Equal(Password, connection.Password);
        Assert.True(connection.Ssl);
        Assert.False(connection.AbortOnConnectFail);
        Assert.Null(connection.User);
        Assert.Contains("6380", Assert.Single(connection.EndPoints).ToString());
        Assert.DoesNotContain(Password, provider.GetRequiredService<IOptions<RedisConnectionOptions>>().Value.ToString());
    }

    [Theory]
    [InlineData("Redis:Host", null)]
    [InlineData("Redis:Host", "  ")]
    [InlineData("Redis:Host", "redis,password=other")]
    [InlineData("Redis:Host", "<script>")]
    [InlineData("Redis:Port", "0")]
    [InlineData("Redis:Port", "70000")]
    [InlineData("Redis:Password", null)]
    [InlineData("Redis:Password", " ")]
    public void InvalidConnection_FailsAtStartupWithoutValues(string key, string? value)
    {
        var exception = Assert.Throws<OptionsValidationException>(() => Start((key, value)));

        Assert.Contains(key, exception.Message);
        Assert.DoesNotContain(Password, exception.Message);
        Assert.DoesNotContain("password=other", exception.Message);
    }

    [Fact]
    public void UnknownKey_FailsAtStartup()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Start(("Redis:Pasword", "typo")));

        Assert.DoesNotContain(Password, exception.ToString());
    }

    [Fact]
    public void NamedCacheAndCodeConfiguration_AreAccepted()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching("reports", Configuration(
                ("Caching:reports:CacheKeyPrefix", "r:"),
                ("Caching:reports:DefaultEntryOptions:Duration", "00:01:00"),
                ("Caching:reports:DefaultEntryOptions:DistributedCacheDuration", "00:10:00")))
            .WithEngineRedis(options =>
            {
                options.Host = "localhost";
                options.Password = Password;
            });
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();

        Assert.Equal("r:", provider.GetRequiredService<IOptionsMonitor<FusionCacheOptions>>().Get("reports").BackplaneChannelPrefix);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        var builder = new ServiceCollection().AddEngineCaching(Configuration());

        Assert.Throws<ArgumentNullException>(() => RedisCachingExtensions.WithEngineRedis(null!, Configuration()));
        Assert.Throws<ArgumentNullException>(() => builder.WithEngineRedis((IConfiguration)null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithEngineRedis((Action<RedisConnectionOptions>)null!));
    }

    private static void Start(params (string Key, string? Value)[] changes)
    {
        var configuration = Configuration(changes);
        var services = new ServiceCollection();
        services.AddEngineCaching(configuration).WithEngineRedis(configuration);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
    }

    private static IConfiguration Configuration(params (string Key, string? Value)[] changes)
    {
        var values = new Dictionary<string, string?>
        {
            ["Caching:CacheKeyPrefix"] = "app:",
            ["Caching:DefaultEntryOptions:Duration"] = "00:05:00",
            ["Redis:Host"] = "localhost",
            ["Redis:Password"] = Password,
        };

        foreach (var (key, value) in changes)
        {
            values[key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
