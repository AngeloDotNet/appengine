namespace AppEngine.Idempotency.Redis.Tests;

// Un archivio su Redis vero, con un prefisso nuovo: i test non si vedono tra loro e non svuotano il server
internal sealed class TestStore : IAsyncDisposable
{
    private readonly ServiceProvider services;

    private TestStore(ServiceProvider services, string prefix)
    {
        this.services = services;
        Prefix = prefix;
        Store = services.GetRequiredService<IIdempotencyStore>();
    }

    public string Prefix { get; }

    public IIdempotencyStore Store { get; }

    public static TestStore Create(Action<Dictionary<string, string?>>? configure = null, string? prefix = null)
    {
        prefix ??= $"test-{Guid.NewGuid():N}:";
        var settings = new Dictionary<string, string?> { ["Idempotency:KeyPrefix"] = prefix };
        configure?.Invoke(settings);
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(RealRedisFactAttribute.Configuration())
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection()
            .AddLogging()
            .AddEngineIdempotency(configuration)
            .AddEngineRedisIdempotencyStore(configuration)
            .BuildServiceProvider();

        return new TestStore(services, prefix);
    }

    public Task<IdempotencyReservation> ReserveAsync(string key = "key", string owner = "alice", string fingerprint = "print")
        => Store.ReserveAsync(key, owner, fingerprint, TimeSpan.FromHours(1), CancellationToken.None);

    public Task CompleteAsync(string key, IdempotencyReservation reservation, IdempotentResponse response, TimeSpan? lifetime = null)
        => Store.CompleteAsync(key, reservation.Token!, response, lifetime ?? TimeSpan.FromHours(1), CancellationToken.None);

    public static IdempotentResponse Response(int bodyBytes = 3)
        => new(201, new Dictionary<string, string[]> { ["Location"] = ["/orders/1"] }, new byte[bodyBytes]);

    public ValueTask DisposeAsync() => services.DisposeAsync();
}
