namespace AppEngine.Idempotency.Stores;

// Archivio in memoria, valido per un solo container. Un unico lock: prenotazione e conteggio dello spazio restano coerenti
internal sealed class MemoryIdempotencyStore(IOptions<IdempotencySettings> options, TimeProvider timeProvider) : IIdempotencyStore
{
    private const int EntryOverhead = 256;
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan FullSweepInterval = TimeSpan.FromSeconds(1);

    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> usedByOwner = new(StringComparer.Ordinal);
    private readonly Lock gate = new();
    private readonly long maxBytes = options.Value.MemoryStoreMaxBytes;
    private readonly long maxBytesPerUser = options.Value.MemoryStoreMaxBytesPerUser;
    private long usedBytes;
    private DateTimeOffset lastSweep;

    public Task<IdempotencyReservation> ReserveAsync(string key, string owner, string fingerprint, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var now = timeProvider.GetUtcNow();
            if (now - lastSweep >= SweepInterval)
            {
                Sweep(now);
            }

            if (entries.TryGetValue(key, out var existing))
            {
                if (existing.ExpiresAt > now)
                {
                    return Task.FromResult(new IdempotencyReservation(null, existing.Fingerprint, existing.Response));
                }

                Remove(key, existing);
            }

            var size = EntryOverhead + ((key.Length + fingerprint.Length) * sizeof(char));
            if (!Fits(owner, size) && now - lastSweep >= FullSweepInterval)
            {
                Sweep(now);
            }

            if (!Fits(owner, size))
            {
                throw new InvalidOperationException("The idempotency memory store is full, or the user has used their share of it.");
            }

            var token = Guid.NewGuid().ToString("N");
            entries[key] = new Entry(token, owner, fingerprint, null, now + lifetime, size);
            Charge(owner, size);

            return Task.FromResult(new IdempotencyReservation(token, fingerprint, null));
        }
    }

    public Task CompleteAsync(string key, string token, IdempotentResponse response, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            if (!entries.TryGetValue(key, out var entry) || entry.Token != token)
            {
                return Task.CompletedTask;
            }

            var size = entry.Size + SizeOf(response);
            if (!Fits(entry.Owner, size - entry.Size))
            {
                // L'operazione è già eseguita: la chiave va ricordata anche quando la risposta non ci sta.
                // Senza corpo le intestazioni non vengono mai ripetute, quindi non si tengono
                response = response with { Headers = new Dictionary<string, string[]>(), Body = null };
                size = entry.Size;
            }

            Charge(entry.Owner, size - entry.Size);
            entries[key] = entry with { Response = response, ExpiresAt = timeProvider.GetUtcNow() + lifetime, Size = size };

            return Task.CompletedTask;
        }
    }

    public Task ReleaseAsync(string key, string token, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            if (entries.TryGetValue(key, out var entry) && entry.Token == token)
            {
                Remove(key, entry);
            }

            return Task.CompletedTask;
        }
    }

    private static long SizeOf(IdempotentResponse response)
        => (response.Body?.Length ?? 0)
            + response.Headers.Sum(header => (long)(header.Key.Length + header.Value.Sum(value => value.Length)) * sizeof(char));

    private bool Fits(string owner, long added)
        => usedBytes + added <= maxBytes && usedByOwner.GetValueOrDefault(owner) + added <= maxBytesPerUser;

    private void Charge(string owner, long bytes)
    {
        usedBytes += bytes;

        var used = usedByOwner.GetValueOrDefault(owner) + bytes;
        if (used == 0)
        {
            usedByOwner.Remove(owner);
        }
        else
        {
            usedByOwner[owner] = used;
        }
    }

    private void Sweep(DateTimeOffset now)
    {
        lastSweep = now;
        foreach (var (key, entry) in entries.Where(pair => pair.Value.ExpiresAt <= now).ToArray())
        {
            Remove(key, entry);
        }
    }

    private void Remove(string key, Entry entry)
    {
        entries.Remove(key);
        Charge(entry.Owner, -entry.Size);
    }

    private sealed record Entry(string Token, string Owner, string Fingerprint, IdempotentResponse? Response, DateTimeOffset ExpiresAt, long Size);
}
