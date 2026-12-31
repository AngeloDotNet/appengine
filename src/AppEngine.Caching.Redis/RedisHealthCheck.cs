namespace AppEngine.Caching.Redis;

// Il controllo ha una connessione propria: quelle della cache e del backplane sono interne alle loro librerie.
internal sealed class RedisHealthCheck(IServiceProvider provider) : IHealthCheck, IDisposable
{
    private readonly Lock gate = new();
    private Task<ConnectionMultiplexer>? connection;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // Il client non accetta il token: WaitAsync fa rispettare il timeout del controllo. Gli errori li gestisce il framework.
        var redis = await Connect().WaitAsync(cancellationToken);
        await redis.GetDatabase().PingAsync().WaitAsync(cancellationToken);

        return HealthCheckResult.Healthy();
    }

    public void Dispose()
    {
        lock (gate)
        {
            // La connessione può essere ancora in apertura: si chiude appena è pronta.
            connection?.ContinueWith(
                task => task.Result.Dispose(),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously | TaskContinuationOptions.OnlyOnRanToCompletion,
                TaskScheduler.Default);
        }
    }

    // I timeout predefiniti del client (5 secondi) chiuderebbero il controllo prima di un tempo configurato più lungo.
    internal static ConfigurationOptions Connection(IServiceProvider provider)
    {
        var options = RedisCachingExtensions.Connection(provider);
        var seconds = provider.GetRequiredService<IOptions<RedisConnectionOptions>>().Value.HealthCheckTimeoutSeconds;
        options.ConnectTimeout = options.AsyncTimeout = (int)Math.Min(seconds * 1000L, int.MaxValue);

        return options;
    }

    // Una sola connessione, riusata a ogni controllo; dopo un tentativo fallito se ne apre un'altra.
    private Task<ConnectionMultiplexer> Connect()
    {
        lock (gate)
        {
            if (connection is null || connection.IsFaulted || connection.IsCanceled)
            {
                connection = ConnectionMultiplexer.ConnectAsync(Connection(provider));
            }

            return connection;
        }
    }
}
