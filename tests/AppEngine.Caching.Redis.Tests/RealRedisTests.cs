namespace AppEngine.Caching.Redis.Tests;

public sealed class RealRedisTests
{
    // Unique for each run, so that the tests never read the entries of another one.
    private readonly string prefix = $"engine-test:{Guid.NewGuid():N}:";

    [RealRedisFact]
    public async Task EntryWrittenByAnInstance_IsReadByAnother()
    {
        await using var first = Instance(prefix);
        await using var second = Instance(prefix);

        await first.Cache.SetAsync("key", "value");

        Assert.Equal("value", await second.Cache.GetOrDefaultAsync<string>("key"));
    }

    [RealRedisFact]
    public async Task RemovalOnAnInstance_InvalidatesTheMemoryOfAnother()
    {
        await using var first = Instance(prefix);
        await using var second = Instance(prefix);
        await first.Cache.SetAsync("key", "value");
        Assert.Equal("value", await second.Cache.GetOrDefaultAsync<string>("key"));
        var notified = second.NextNotification();

        await first.Cache.RemoveAsync("key");
        await notified;

        Assert.Null(await second.Cache.GetOrDefaultAsync<string>("key"));
    }

    private static Instance Instance(string prefix)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(Environment.GetEnvironmentVariables()
                .Cast<System.Collections.DictionaryEntry>()
                .Where(variable => ((string)variable.Key).StartsWith(RealRedisFactAttribute.Prefix, StringComparison.OrdinalIgnoreCase))
                .Select(variable => KeyValuePair.Create(
                    "Redis:" + ((string)variable.Key)[RealRedisFactAttribute.Prefix.Length..],
                    (string?)variable.Value)))
            .Build();

        var services = new ServiceCollection();
        services.AddEngineCaching(options =>
        {
            options.CacheKeyPrefix = prefix;
            options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(1);
            // Errors are thrown and operations awaited, so that a problem with Redis makes the test fail.
            options.DefaultEntryOptions.AllowBackgroundDistributedCacheOperations = false;
            options.DefaultEntryOptions.AllowBackgroundBackplaneOperations = false;
            options.DefaultEntryOptions.ReThrowDistributedCacheExceptions = true;
            options.DefaultEntryOptions.ReThrowBackplaneExceptions = true;
            options.DefaultEntryOptions.ReThrowSerializationExceptions = true;
            options.WaitForInitialBackplaneSubscribe = true;
        }).WithEngineRedis(configuration);

        return new Instance(services.BuildServiceProvider());
    }
}
