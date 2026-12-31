namespace AppEngine.Idempotency.Redis.Stores;

// Ogni script è atomico. KEYS: la voce, le scadenze dell'utente (insieme ordinato) e le sue dimensioni (hash, con il totale).
// La quota conta le voci non scadute: quelle scadute si tolgono alla prenotazione successiva, con l'orologio del server
internal static class RedisScripts
{
    private const string Now = """
        local time = redis.call('TIME')
        local now = tonumber(time[1]) * 1000 + math.floor(tonumber(time[2]) / 1000)

        """;

    // Le chiavi dell'utente durano quanto la sua voce più lunga
    private const string Extend = """
        local function extend(ttl)
            for index = 2, 3 do
                if redis.call('PTTL', KEYS[index]) < ttl then
                    redis.call('PEXPIRE', KEYS[index], ttl)
                end
            end
        end

        """;

    // Spazio occupato dall'utente, senza contare la voce in esame
    private const string Used = """
        local function used()
            local total = tonumber(redis.call('HGET', KEYS[3], '#total') or '0')
            local own = tonumber(redis.call('HGET', KEYS[3], KEYS[1]) or '0')
            return total - own, own
        end

        """;

    // ARGV: token, impronta, durata in ms, dimensione, quota. Esito: {1} presa, {2} quota esaurita, {0, impronta, risposta}
    public const string Reserve = Now + Extend + Used + """
        local existing = redis.call('HMGET', KEYS[1], 'f', 'r')
        if existing[1] then
            return { 0, existing[1], existing[2] or '' }
        end
        for _, member in ipairs(redis.call('ZRANGEBYSCORE', KEYS[2], '-inf', now, 'LIMIT', 0, 1000)) do
            local size = tonumber(redis.call('HGET', KEYS[3], member) or '0')
            redis.call('HINCRBY', KEYS[3], '#total', -size)
            redis.call('HDEL', KEYS[3], member)
            redis.call('ZREM', KEYS[2], member)
        end
        local others = used()
        local size = tonumber(ARGV[4])
        if others + size > tonumber(ARGV[5]) then
            return { 2 }
        end
        local duration = tonumber(ARGV[3])
        redis.call('HSET', KEYS[1], 't', ARGV[1], 'f', ARGV[2])
        redis.call('PEXPIRE', KEYS[1], duration)
        redis.call('HSET', KEYS[3], KEYS[1], size, '#total', others + size)
        redis.call('ZADD', KEYS[2], now + duration, KEYS[1])
        extend(duration)
        return { 1 }
        """;

    // ARGV: token, durata in ms. Una voce già completata non va accorciata
    public const string Renew = Now + Extend + """
        if redis.call('HGET', KEYS[1], 't') ~= ARGV[1] or redis.call('HEXISTS', KEYS[1], 'r') == 1 then
            return 0
        end
        local duration = tonumber(ARGV[2])
        redis.call('PEXPIRE', KEYS[1], duration)
        redis.call('ZADD', KEYS[2], now + duration, KEYS[1])
        extend(duration)
        return 1
        """;

    // ARGV: token, risposta, sua dimensione, risposta senza corpo, sua dimensione, quota, durata in ms
    public const string Complete = Now + Extend + Used + """
        if redis.call('HGET', KEYS[1], 't') ~= ARGV[1] then
            return 0
        end
        local others, own = used()
        local response = ARGV[2]
        local size = own + tonumber(ARGV[3])
        if others + size > tonumber(ARGV[6]) then
            response = ARGV[4]
            size = own + tonumber(ARGV[5])
        end
        local duration = tonumber(ARGV[7])
        redis.call('HSET', KEYS[1], 'r', response)
        redis.call('PEXPIRE', KEYS[1], duration)
        redis.call('HSET', KEYS[3], KEYS[1], size, '#total', others + size)
        redis.call('ZADD', KEYS[2], now + duration, KEYS[1])
        extend(duration)
        return 1
        """;

    // ARGV: token
    public const string Release = """
        if redis.call('HGET', KEYS[1], 't') ~= ARGV[1] then
            return 0
        end
        local size = tonumber(redis.call('HGET', KEYS[3], KEYS[1]) or '0')
        redis.call('DEL', KEYS[1])
        redis.call('HINCRBY', KEYS[3], '#total', -size)
        redis.call('HDEL', KEYS[3], KEYS[1])
        redis.call('ZREM', KEYS[2], KEYS[1])
        return 1
        """;
}
