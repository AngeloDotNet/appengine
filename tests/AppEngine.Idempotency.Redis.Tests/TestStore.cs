namespace AppEngine.Idempotency.Redis.Tests;

// Un archivio su Redis vero, con un prefisso nuovo: i test non si vedono tra loro e non svuotano il server
internal sealed class TestStore : IAsyncDisposable
{
    private readonly ServiceProvider services;

    private TestStore(ServiceProvider services, string prefix, Warnings warnings)
    {
        this.services = services;
        Messages = warnings.Messages;
        Prefix = prefix;
        Store = services.GetRequiredService<IIdempotencyStore>();
    }

    public string Prefix { get; }

    public IIdempotencyStore Store { get; }

    public IReadOnlyCollection<string> Messages { get; }

    public static TestStore Create(Action<Dictionary<string, string?>>? configure = null, string? prefix = null)
    {
        prefix ??= $"test-{Guid.NewGuid():N}:";
        var settings = new Dictionary<string, string?> { ["Idempotency:KeyPrefix"] = prefix };
        configure?.Invoke(settings);
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(RealRedisFactAttribute.Configuration())
            .AddInMemoryCollection(settings)
            .Build();

        var warnings = new Warnings();
        var services = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(warnings))
            .AddEngineIdempotency(configuration)
            .AddEngineRedisIdempotencyStore(configuration)
            .BuildServiceProvider();

        return new TestStore(services, prefix, warnings);
    }

    public Task<IdempotencyReservation> ReserveAsync(string key = "key", string owner = "alice", string fingerprint = "print")
        => Store.ReserveAsync(key, owner, fingerprint, TimeSpan.FromHours(1), CancellationToken.None);

    public Task CompleteAsync(string key, IdempotencyReservation reservation, IdempotentResponse response, TimeSpan? lifetime = null)
        => Store.CompleteAsync(key, reservation.Token!, response, lifetime ?? TimeSpan.FromHours(1), CancellationToken.None);

    public static IdempotentResponse Response(int bodyBytes = 3)
        => new(201, new Dictionary<string, string[]> { ["Location"] = ["/orders/1"] }, new byte[bodyBytes]);

    public ValueTask DisposeAsync() => services.DisposeAsync();

    // Raccoglie gli avvisi scritti dall'archivio
    private sealed class Warnings : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Messages.Enqueue(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }
}
