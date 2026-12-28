namespace AppEngine.Caching.Tests;

public sealed class NamedCacheTests
{
    [Fact]
    public async Task NamedCaches_HaveOwnOptionsAndDoNotShareEntries()
    {
        var services = new ServiceCollection();
        var configuration = Configuration(
            ("Caching:products:CacheKeyPrefix", "p:"),
            ("Caching:products:DefaultEntryOptions:Duration", "00:01:00"),
            ("Caching:users:CacheKeyPrefix", "u:"),
            ("Caching:users:DefaultEntryOptions:Duration", "00:02:00"));
        services.AddEngineCaching("products", configuration);
        services.AddEngineCaching("users", configuration);
        await using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IStartupValidator>().Validate();

        var caches = provider.GetRequiredService<IFusionCacheProvider>();
        var products = caches.GetCache("products");
        var users = caches.GetCache("users");
        await products.SetAsync("key", "value");

        Assert.Same(products, provider.GetRequiredKeyedService<IFusionCache>("products"));
        Assert.Equal("value", await products.GetOrDefaultAsync<string>("key"));
        Assert.Null(await users.GetOrDefaultAsync<string>("key"));
        Assert.Equal(TimeSpan.FromMinutes(1), products.DefaultEntryOptions.Duration);
        Assert.Equal(TimeSpan.FromMinutes(2), users.DefaultEntryOptions.Duration);
        Assert.Equal("users", users.CacheName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DefaultAndNamedCache_ReadTheSameSection(bool defaultFirst)
    {
        var services = new ServiceCollection();
        var configuration = Configuration(
            ("Caching:CacheKeyPrefix", "app:"),
            ("Caching:DefaultEntryOptions:Duration", "00:05:00"),
            ("Caching:Distributed-reports:CacheKeyPrefix", "r:"),
            ("Caching:Distributed-reports:DefaultEntryOptions:Duration", "00:10:00"));

        if (defaultFirst)
        {
            services.AddEngineCaching(configuration);
        }

        services.AddEngineCaching("distributed-reports", configuration);

        if (!defaultFirst)
        {
            services.AddEngineCaching(configuration);
        }

        using var provider = services.BuildServiceProvider();
        var monitor = provider.GetRequiredService<IOptionsMonitor<FusionCacheOptions>>();

        Assert.Equal(TimeSpan.FromMinutes(5), provider.GetRequiredService<IFusionCache>().DefaultEntryOptions.Duration);
        Assert.Equal("r:", monitor.Get("distributed-reports").CacheKeyPrefix);
    }

    [Theory]
    [InlineData("Caching:reports:CacheKeyPrefix", null)]
    [InlineData("Caching:reports:DefaultEntryOptions:Duration", null)]
    [InlineData("Caching:reports:DefaultEntryOptions:DistributedCacheDuration", "00:01:00")]
    public void NamedCache_InvalidConfiguration_FailsAtStartup(string key, string? value)
    {
        var values = new Dictionary<string, string?>
        {
            ["Caching:reports:CacheKeyPrefix"] = "r:",
            ["Caching:reports:DefaultEntryOptions:Duration"] = "00:10:00",
            [key] = value,
        };
        var services = new ServiceCollection();
        services.AddEngineCaching("reports", new ConfigurationBuilder().AddInMemoryCollection(values).Build());
        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains(key, exception.Message);
    }

    [Fact]
    public void DefaultCache_SubSectionOfUnregisteredCache_FailsAtStartup()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Configuration(("Caching:ghost:CacheKeyPrefix", "g:")));
        using var provider = services.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("a:b")]
    [InlineData("defaultentryoptions")]
    [InlineData("CacheKeyPrefix")]
    public void AddEngineCaching_InvalidName_Throws(string cacheName)
        => Assert.Throws<ArgumentException>(() => new ServiceCollection().AddEngineCaching(cacheName, Configuration()));

    [Fact]
    public void AddEngineCaching_DuplicateName_Throws()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching("reports", Configuration());

        Assert.Throws<InvalidOperationException>(() => services.AddEngineCaching("Reports", Configuration()));
    }

    private static IConfiguration Configuration(params (string Key, string? Value)[] values)
        => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => v.Value)).Build();
}
