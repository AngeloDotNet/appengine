namespace AppEngine.Caching.Tests;

// No fixed waits: entries are expired explicitly and factories are blocked on tasks completed by the test.
public sealed class CacheBehaviorTests : IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly IFusionCache cache;

    public CacheBehaviorTests()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(options =>
        {
            options.CacheKeyPrefix = "app:";
            options.DefaultEntryOptions.Duration = TimeSpan.FromHours(1);
        });
        provider = services.BuildServiceProvider();
        cache = provider.GetRequiredService<IFusionCache>();
    }

    public ValueTask DisposeAsync() => provider.DisposeAsync();

    [Fact]
    public async Task SameLogicalKey_IsIsolatedByTenantAndUser()
    {
        await cache.SetAsync(CacheKeys.ForTenantUser("a", "1", "orders"), "of a1");

        Assert.Null(await cache.GetOrDefaultAsync<string>(CacheKeys.ForTenantUser("a", "2", "orders")));
        Assert.Null(await cache.GetOrDefaultAsync<string>(CacheKeys.ForTenantUser("b", "1", "orders")));
        Assert.Null(await cache.GetOrDefaultAsync<string>(CacheKeys.ForTenant("a", "orders")));
    }

    [Fact]
    public async Task FailSafe_FactoryFails_ReturnsTheExpiredValue()
    {
        await cache.SetAsync("key", "old", options => options.SetFailSafe(true));
        await cache.ExpireAsync("key", options => options.SetFailSafe(true));

        var value = await cache.GetOrSetAsync<string>(
            "key",
            (_, _) => throw new InvalidOperationException("source down"),
            options => options.SetFailSafe(true));

        Assert.Equal("old", value);
    }

    [Fact]
    public async Task FailSafeDisabled_FactoryFails_Throws()
        => await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await cache.GetOrSetAsync<string>("key", (_, _) => throw new InvalidOperationException("source down")));

    [Fact]
    public async Task HardTimeout_SlowFactory_Throws()
    {
        var never = new TaskCompletionSource<string>();

        await Assert.ThrowsAsync<SyntheticTimeoutException>(async () => await cache.GetOrSetAsync<string>(
            "key",
            (_, _) => never.Task,
            options => options.SetFactoryTimeouts(hardTimeout: TimeSpan.FromMilliseconds(20))));
    }

    [Fact]
    public async Task SoftTimeout_SlowFactory_ReturnsTheExpiredValue()
    {
        var never = new TaskCompletionSource<string>();
        await cache.SetAsync("key", "old", options => options.SetFailSafe(true));
        await cache.ExpireAsync("key", options => options.SetFailSafe(true));

        var value = await cache.GetOrSetAsync<string>(
            "key",
            (_, _) => never.Task,
            options => options.SetFailSafe(true).SetFactoryTimeouts(softTimeout: TimeSpan.FromMilliseconds(20)));

        Assert.Equal("old", value);
    }

    [Fact]
    public async Task EagerRefresh_ReadsPastTheThreshold_RefreshInBackground()
    {
        var refreshed = new TaskCompletionSource();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var entry = new FusionCacheEntryOptions(TimeSpan.FromHours(1)) { EagerRefreshThreshold = 0.000001f };
        await cache.SetAsync("key", "old", entry);

        while (!refreshed.Task.IsCompleted)
        {
            limit.Token.ThrowIfCancellationRequested();
            await cache.GetOrSetAsync<string>(
                "key",
                (_, _) =>
                {
                    refreshed.TrySetResult();
                    return Task.FromResult("new");
                },
                entry);
            await Task.Yield();
        }

        await refreshed.Task;
    }

    [Fact]
    public async Task RemoveByTag_RemovesOnlyTheTaggedEntries()
    {
        await cache.SetAsync("tagged", "value", tags: ["orders"]);
        await cache.SetAsync("other", "value", tags: ["users"]);

        await cache.RemoveByTagAsync("orders");

        Assert.Null(await cache.GetOrDefaultAsync<string>("tagged"));
        Assert.Equal("value", await cache.GetOrDefaultAsync<string>("other"));
    }

    [Fact]
    public async Task Stampede_ConcurrentMisses_RunTheFactoryOnce()
    {
        var gate = new TaskCompletionSource<string>();
        var runs = 0;

        var calls = Enumerable.Range(0, 20)
            .Select(_ => cache.GetOrSetAsync<string>(
                "key",
                (_, _) =>
                {
                    Interlocked.Increment(ref runs);
                    return gate.Task;
                }).AsTask())
            .ToArray();
        gate.SetResult("value");

        Assert.All(await Task.WhenAll(calls), value => Assert.Equal("value", value));
        Assert.Equal(1, runs);
    }
}
