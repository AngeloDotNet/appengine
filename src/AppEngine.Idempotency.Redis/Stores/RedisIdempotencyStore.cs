namespace AppEngine.Idempotency.Redis.Stores;

// Archivio condiviso tra le istanze. La prenotazione è breve e viene rinnovata da chi la detiene finché l'istanza è viva
internal sealed partial class RedisIdempotencyStore(
    IOptions<IdempotencySettings> settings,
    IOptions<IdempotencyRedisOptions> redis,
    TimeProvider timeProvider,
    ILogger<RedisIdempotencyStore> logger) : IIdempotencyStore, IAsyncDisposable, IDisposable
{
    private const int EntryOverhead = 256;

    private readonly Dictionary<string, Reservation> running = new(StringComparer.Ordinal);
    private readonly Lock gate = new();
    private readonly TimeSpan reservationTime = TimeSpan.FromSeconds(settings.Value.ReservationSeconds);
    private Task<ConnectionMultiplexer>? connection;

    public async Task<IdempotencyReservation> ReserveAsync(string key, string owner, string fingerprint, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var prefix = settings.Value.KeyPrefix;
        var entry = $"{prefix}idempotency:{key}";
        RedisKey[] keys = [entry, $"{prefix}idempotency-expiry:{owner}", $"{prefix}idempotency-sizes:{owner}"];
        var token = Guid.NewGuid().ToString("N");
        var size = EntryOverhead + entry.Length + fingerprint.Length;

        var result = (RedisResult[])(await EvaluateAsync(RedisScripts.Reserve, keys,
            [token, fingerprint, (long)Shorter(reservationTime, lifetime).TotalMilliseconds, size, settings.Value.MaxStoredBytesPerUser],
            cancellationToken))!;

        switch ((int)result[0])
        {
            case 1:
                Start(token, keys, lifetime);
                return new IdempotencyReservation(token, fingerprint, null);
            case 2:
                throw new InvalidOperationException("The user has used their share of the idempotency store.");
            default:
                var saved = (string?)result[2];
                return new IdempotencyReservation(null, (string)result[1]!,
                    string.IsNullOrEmpty(saved) ? null : JsonSerializer.Deserialize<IdempotentResponse>(saved));
        }
    }

    public async Task CompleteAsync(string key, string token, IdempotentResponse response, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        if (Find(token) is not { } reservation)
        {
            return;
        }

        var full = JsonSerializer.SerializeToUtf8Bytes(response);
        // Senza corpo le intestazioni non vengono mai ripetute, quindi non si tengono
        var stripped = JsonSerializer.SerializeToUtf8Bytes(response with { Headers = new Dictionary<string, string[]>(), Body = null });

        // Se il salvataggio fallisce il rinnovo continua: l'operazione è eseguita e non va ripetuta
        await EvaluateAsync(RedisScripts.Complete, reservation.Keys,
            [token, full, full.Length, stripped, stripped.Length, settings.Value.MaxStoredBytesPerUser, (long)lifetime.TotalMilliseconds],
            cancellationToken);

        await StopAsync(token);
    }

    public async Task ReleaseAsync(string key, string token, CancellationToken cancellationToken)
    {
        if (Find(token) is not { } reservation)
        {
            return;
        }

        // Il rinnovo si ferma prima: se la cancellazione fallisce, la chiave scade da sola
        await StopAsync(token);
        await EvaluateAsync(RedisScripts.Release, reservation.Keys, [token], cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        string[] tokens;
        lock (gate)
        {
            tokens = [.. running.Keys];
        }

        foreach (var token in tokens)
        {
            await StopAsync(token);
        }

        // La connessione può essere ancora in apertura o non essere mai riuscita
        if (connection is { } pending && await Task.WhenAny(pending) is { IsCompletedSuccessfully: true })
        {
            await (await pending).DisposeAsync();
        }
    }

    // Chiusura sincrona del contenitore: i rinnovi si annullano senza attenderli
    public void Dispose()
    {
        lock (gate)
        {
            foreach (var reservation in running.Values)
            {
                reservation.Stop.Cancel();
            }

            running.Clear();
            connection?.ContinueWith(
                task => task.Result.Dispose(),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously | TaskContinuationOptions.OnlyOnRanToCompletion,
                TaskScheduler.Default);
        }
    }

    private static TimeSpan Shorter(TimeSpan first, TimeSpan second) => first < second ? first : second;

    private async Task<RedisResult> EvaluateAsync(string script, RedisKey[] keys, RedisValue[] values, CancellationToken cancellationToken)
    {
        // Il client non accetta il token: WaitAsync lo fa rispettare
        var server = await Connect().WaitAsync(cancellationToken);

        return await server.GetDatabase().ScriptEvaluateAsync(script, keys, values).WaitAsync(cancellationToken);
    }

    // Una sola connessione, riusata; dopo un tentativo fallito se ne apre un'altra
    private Task<ConnectionMultiplexer> Connect()
    {
        lock (gate)
        {
            if (connection is null || connection.IsFaulted || connection.IsCanceled)
            {
                var options = new ConfigurationOptions
                {
                    Password = redis.Value.Password,
                    Ssl = redis.Value.UseTls,
                    // L'applicazione parte anche con Redis fermo: le richieste con la chiave ricevono 503
                    AbortOnConnectFail = false,
                };
                options.EndPoints.Add(redis.Value.Host!, redis.Value.Port);
                connection = ConnectionMultiplexer.ConnectAsync(options);
            }

            return connection;
        }
    }

    private void Start(string token, RedisKey[] keys, TimeSpan lifetime)
    {
        var stop = new CancellationTokenSource();
        lock (gate)
        {
            running[token] = new Reservation(keys, stop, RenewAsync(token, keys, lifetime, stop.Token));
        }
    }

    private Reservation? Find(string token)
    {
        lock (gate)
        {
            return running.GetValueOrDefault(token);
        }
    }

    private async Task StopAsync(string token)
    {
        Reservation? reservation;
        lock (gate)
        {
            if (!running.Remove(token, out reservation))
            {
                return;
            }
        }

        await reservation.Stop.CancelAsync();
        await reservation.Renewal;
        reservation.Stop.Dispose();
    }

    private async Task RenewAsync(string token, RedisKey[] keys, TimeSpan lifetime, CancellationToken stop)
    {
        var until = timeProvider.GetUtcNow() + lifetime;
        using var timer = new PeriodicTimer(reservationTime / 3, timeProvider);

        try
        {
            // Oltre la durata della chiave non si rinnova più: nessuna prenotazione resta per sempre
            while (await timer.WaitForNextTickAsync(stop) && timeProvider.GetUtcNow() < until)
            {
                try
                {
                    var server = await Connect().WaitAsync(stop);
                    var renewed = await server.GetDatabase()
                        .ScriptEvaluateAsync(RedisScripts.Renew, keys, [token, (long)reservationTime.TotalMilliseconds])
                        .WaitAsync(stop);
                    if ((int)renewed == 0)
                    {
                        return;
                    }
                }
                catch (Exception exception) when (!stop.IsCancellationRequested)
                {
                    LogNotRenewed(exception);
                }
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // La richiesta è finita o l'applicazione si sta chiudendo
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The reservation of an idempotency key could not be renewed")]
    private partial void LogNotRenewed(Exception exception);

    private sealed record Reservation(RedisKey[] Keys, CancellationTokenSource Stop, Task Renewal);
}
