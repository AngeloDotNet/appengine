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

        var result = (RedisResult[])(await ReserveScriptAsync(keys, token,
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
        // Senza prenotazione la risposta non si può salvare: un nuovo tentativo eseguirà di nuovo l'operazione
        if (Find(token) is not { } reservation)
        {
            LogNotSaved();
            return;
        }

        var full = JsonSerializer.SerializeToUtf8Bytes(response);
        // Senza corpo le intestazioni non vengono mai ripetute, quindi non si tengono
        var stripped = JsonSerializer.SerializeToUtf8Bytes(response with { Headers = new Dictionary<string, string[]>(), Body = null });

        // Se il salvataggio fallisce il rinnovo continua: l'operazione è eseguita e non va ripetuta
        var saved = await EvaluateAsync(RedisScripts.Complete, reservation.Keys,
            [token, full, full.Length, stripped, stripped.Length, settings.Value.MaxStoredBytesPerUser, (long)lifetime.TotalMilliseconds],
            cancellationToken);
        if ((int)saved == 0)
        {
            LogNotSaved();
        }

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

    // Se l'attesa si interrompe, Redis può eseguire lo stesso lo script: la prenotazione resterebbe senza proprietario
    private async Task<RedisResult> ReserveScriptAsync(RedisKey[] keys, string token, RedisValue[] values, CancellationToken cancellationToken)
    {
        var database = (await Connect().WaitAsync(cancellationToken)).GetDatabase();

        try
        {
            return await database.ScriptEvaluateAsync(RedisScripts.Reserve, keys, values).WaitAsync(cancellationToken);
        }
        catch
        {
            await AbandonAsync(database, keys, token);
            throw;
        }
    }

    // Stessa connessione, quindi Redis lo esegue dopo la prenotazione. Non si attende la risposta
    private async Task AbandonAsync(IDatabase database, RedisKey[] keys, string token)
    {
        try
        {
            await database.ScriptEvaluateAsync(RedisScripts.Release, keys, [token], CommandFlags.FireAndForget);
        }
        catch (Exception exception)
        {
            // La chiave scade comunque dopo ReservationSeconds; al chiamante va l'errore originale
            LogNotReleased(exception);
        }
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

        // Il rinnovo è terminato da solo: la voce non serve più
        if (!stop.IsCancellationRequested)
        {
            Forget(token);
        }
    }

    private void Forget(string token)
    {
        lock (gate)
        {
            if (running.Remove(token, out var reservation))
            {
                reservation.Stop.Dispose();
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The reservation of an idempotency key could not be renewed")]
    private partial void LogNotRenewed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The response of an idempotency key was not saved: the reservation had expired")]
    private partial void LogNotSaved();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The reservation of an interrupted request could not be released")]
    private partial void LogNotReleased(Exception exception);

    private sealed record Reservation(RedisKey[] Keys, CancellationTokenSource Stop, Task Renewal);
}
