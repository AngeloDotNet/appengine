namespace AppEngine.Caching.Redis.Tests;

// The in-memory doubles of one Redis server, shared by the instances of a test.
internal sealed class FakeRedis
{
    private readonly MemoryDistributedCache store = new(ConfigOptions.Create(new MemoryDistributedCacheOptions()));
    private readonly string connectionId = Guid.NewGuid().ToString("N");

    public Instance Instance(string prefix, Action<FusionCacheOptions>? configure = null)
    {
        var services = new ServiceCollection();
        var builder = services.AddEngineCaching(options =>
        {
            options.CacheKeyPrefix = prefix;
            options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(5);
            // Operations run in the foreground, so the tests do not wait for them.
            options.DefaultEntryOptions.AllowBackgroundDistributedCacheOperations = false;
            options.DefaultEntryOptions.AllowBackgroundBackplaneOperations = false;
            options.WaitForInitialBackplaneSubscribe = true;
            configure?.Invoke(options);
        });
        RedisCachingExtensions.Attach(
            builder,
            _ => store,
            _ => new MemoryBackplane(ConfigOptions.Create(new MemoryBackplaneOptions { ConnectionId = connectionId })));

        return new Instance(services.BuildServiceProvider());
    }
}

internal sealed class Instance(ServiceProvider provider) : IAsyncDisposable
{
    public IFusionCache Cache { get; } = provider.GetRequiredService<IFusionCache>();

    // Completes at the first notification from another instance: the delivery is not immediate.
    public Task NextNotification()
    {
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Cache.Events.Backplane.MessageReceived += (_, _) => received.TrySetResult();

        return received.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    public ValueTask DisposeAsync() => provider.DisposeAsync();
}
