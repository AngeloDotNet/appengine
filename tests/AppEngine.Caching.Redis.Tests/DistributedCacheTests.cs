namespace AppEngine.Caching.Redis.Tests;

public sealed class DistributedCacheTests
{
    [Fact]
    public async Task EntryWrittenByAnInstance_IsReadByAnother()
    {
        var redis = new FakeRedis();
        await using var first = redis.Instance("app:");
        await using var second = redis.Instance("app:");

        await first.Cache.SetAsync("key", new Product(1, "name"));

        Assert.Equal(new Product(1, "name"), await second.Cache.GetOrDefaultAsync<Product>("key"));
    }

    [Fact]
    public async Task ApplicationsWithDifferentPrefixes_DoNotShareEntries()
    {
        var redis = new FakeRedis();
        await using var first = redis.Instance("a:");
        await using var second = redis.Instance("b:");

        await first.Cache.SetAsync("key", "value");

        Assert.Null(await second.Cache.GetOrDefaultAsync<string>("key"));
    }

    [Fact]
    public async Task AutoClone_ReturnsACopy()
    {
        var redis = new FakeRedis();
        await using var instance = redis.Instance("app:", options => options.DefaultEntryOptions.EnableAutoClone = true);
        var value = new List<string> { "a" };
        await instance.Cache.SetAsync("key", value);

        var read = await instance.Cache.GetOrDefaultAsync<List<string>>("key");

        Assert.Equal(value, read);
        Assert.NotSame(value, read);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangeOnAnInstance_InvalidatesTheMemoryOfAnother(bool remove)
    {
        var redis = new FakeRedis();
        await using var first = redis.Instance("app:");
        await using var second = redis.Instance("app:");
        await first.Cache.SetAsync("key", "old");
        Assert.Equal("old", await second.Cache.GetOrDefaultAsync<string>("key"));
        var notified = second.NextNotification();

        if (remove)
        {
            await first.Cache.RemoveAsync("key");
        }
        else
        {
            await first.Cache.SetAsync("key", "new");
        }

        await notified;
        Assert.Equal(remove ? null : "new", await second.Cache.GetOrDefaultAsync<string>("key"));
    }

    [Fact]
    public async Task Notifications_ReachOnlyTheApplicationsWithTheSamePrefix()
    {
        var redis = new FakeRedis();
        await using var first = redis.Instance("a:");
        await using var other = redis.Instance("b:");
        await using var same = redis.Instance("a:");
        await other.Cache.GetOrDefaultAsync<string>("key");
        await same.Cache.GetOrDefaultAsync<string>("key");
        var toOther = other.NextNotification();
        var toSame = same.NextNotification();

        await first.Cache.SetAsync("key", "value");
        await toSame;

        Assert.False(toOther.IsCompleted);
    }

    private sealed record Product(int Id, string Name);
}
