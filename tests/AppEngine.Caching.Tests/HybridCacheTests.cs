namespace AppEngine.Caching.Tests;

public sealed class HybridCacheTests
{
    [Fact]
    public void AddEngineCaching_WithoutActivation_DoesNotRegisterHybridCache()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Valid);
        using var provider = services.BuildServiceProvider();

        Assert.Null(provider.GetService<HybridCache>());
    }

    [Fact]
    public async Task AsHybridCache_SharesEntriesAndPrefixWithFusionCache()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var services = new ServiceCollection();
        services.AddEngineCaching(Valid).WithMemoryCache(memory).AsHybridCache();
        await using var provider = services.BuildServiceProvider();
        var hybrid = provider.GetRequiredService<HybridCache>();
        var fusion = provider.GetRequiredService<IFusionCache>();

        await hybrid.SetAsync("key", "value");

        Assert.Equal("value", await fusion.GetOrDefaultAsync<string>("key"));
        Assert.True(memory.TryGetValue("app:key", out _));
        Assert.Equal("value", await hybrid.GetOrCreateAsync("key", _ => ValueTask.FromResult("other")));
    }

    [Fact]
    public async Task AsHybridCache_RemoveByTag_InvalidatesEntry()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Valid).AsHybridCache();
        await using var provider = services.BuildServiceProvider();
        var hybrid = provider.GetRequiredService<HybridCache>();
        await hybrid.SetAsync("key", "value", tags: ["products"]);

        await hybrid.RemoveByTagAsync("products");

        Assert.Equal("new", await hybrid.GetOrCreateAsync("key", _ => ValueTask.FromResult("new")));
    }

    [Fact]
    public async Task AsKeyedHybridCacheByCacheName_UsesTheNamedCache()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching("reports", Valid).AsKeyedHybridCacheByCacheName();
        await using var provider = services.BuildServiceProvider();
        var hybrid = provider.GetRequiredKeyedService<HybridCache>("reports");

        await hybrid.SetAsync("key", "value");

        Assert.Equal("value", await provider.GetRequiredKeyedService<IFusionCache>("reports").GetOrDefaultAsync<string>("key"));
    }

    private static void Valid(FusionCacheOptions options)
    {
        options.CacheKeyPrefix = "app:";
        options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(1);
    }
}
