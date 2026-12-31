namespace AppEngine.Idempotency.Redis.Tests;

public sealed class RedisIdempotencyStoreTests
{
    [RealRedisFact]
    public async Task CompletedResponse_IsReturnedToTheNextReservation()
    {
        await using var redis = TestStore.Create();

        var first = await redis.ReserveAsync();
        var running = await redis.ReserveAsync(fingerprint: "other");
        await redis.CompleteAsync("key", first, TestStore.Response());
        var saved = await redis.ReserveAsync();

        Assert.NotNull(first.Token);
        Assert.Null(running.Token);
        Assert.Null(running.Response);
        Assert.Equal("print", running.Fingerprint);
        Assert.Null(saved.Token);
        Assert.Equal(201, saved.Response!.StatusCode);
        Assert.Equal(new byte[3], saved.Response.Body);
        Assert.Equal("/orders/1", Assert.Single(saved.Response.Headers["Location"]));
    }

    [RealRedisFact]
    public async Task SimultaneousReservations_GiveOneToken()
    {
        await using var redis = TestStore.Create();

        var reservations = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => redis.ReserveAsync()));

        Assert.Single(reservations, reservation => reservation.Token is not null);
    }

    [RealRedisFact]
    public async Task Release_FreesTheKey_OnlyForTheHolder()
    {
        await using var redis = TestStore.Create();
        var first = await redis.ReserveAsync();

        await redis.Store.ReleaseAsync("key", "not-the-token", CancellationToken.None);
        var taken = await redis.ReserveAsync();
        await redis.Store.ReleaseAsync("key", first.Token!, CancellationToken.None);
        var again = await redis.ReserveAsync();

        Assert.Null(taken.Token);
        Assert.NotNull(again.Token);
    }

    [RealRedisFact]
    public async Task UserOverTheirQuota_DoesNotBlockOtherUsers()
    {
        // Spazio per una sola prenotazione per ogni utente
        await using var redis = TestStore.Create(settings => settings["Idempotency:MaxStoredBytesPerUser"] = "500");
        var first = await redis.ReserveAsync("key-1");

        await Assert.ThrowsAsync<InvalidOperationException>(() => redis.ReserveAsync("key-2"));
        var other = await redis.ReserveAsync("key-3", owner: "bob");
        await redis.Store.ReleaseAsync("key-1", first.Token!, CancellationToken.None);
        var afterRelease = await redis.ReserveAsync("key-2");

        Assert.NotNull(other.Token);
        Assert.NotNull(afterRelease.Token);
    }

    [RealRedisFact]
    public async Task ResponseOverTheQuota_IsRememberedWithoutBodyAndHeaders()
    {
        await using var redis = TestStore.Create(settings => settings["Idempotency:MaxStoredBytesPerUser"] = "500");
        var first = await redis.ReserveAsync();

        await redis.CompleteAsync("key", first, TestStore.Response(bodyBytes: 1000));
        var saved = await redis.ReserveAsync();

        Assert.Null(saved.Token);
        Assert.Equal(201, saved.Response!.StatusCode);
        Assert.Null(saved.Response.Body);
        Assert.Empty(saved.Response.Headers);
    }

    [RealRedisFact]
    public async Task ExpiredResponse_FreesTheKeyAndTheQuota()
    {
        await using var redis = TestStore.Create(settings => settings["Idempotency:MaxStoredBytesPerUser"] = "500");
        var first = await redis.ReserveAsync("key-1");
        await redis.CompleteAsync("key-1", first, TestStore.Response(), TimeSpan.FromMilliseconds(500));

        // La scadenza è del server: non si può anticipare con un orologio finto
        await Task.Delay(TimeSpan.FromSeconds(1)); // kit-allow: test-sleep — scadenza misurata dal server Redis
        var second = await redis.ReserveAsync("key-2");

        Assert.NotNull(second.Token);
    }

    [RealRedisFact]
    public async Task RunningRequest_KeepsItsKeyBeyondTheReservationTime()
    {
        await using var redis = TestStore.Create(settings => settings["Idempotency:ReservationSeconds"] = "1");
        var first = await redis.ReserveAsync();

        await Task.Delay(TimeSpan.FromSeconds(2.5)); // kit-allow: test-sleep — scadenza misurata dal server Redis
        var second = await redis.ReserveAsync();
        await redis.CompleteAsync("key", first, TestStore.Response());
        var saved = await redis.ReserveAsync();

        Assert.Null(second.Token);
        Assert.NotNull(saved.Response);
    }

    [RealRedisFact]
    public async Task StoppedInstance_LosesItsReservation()
    {
        var stopped = TestStore.Create(settings => settings["Idempotency:ReservationSeconds"] = "1");
        await stopped.ReserveAsync();
        await stopped.DisposeAsync();
        await using var other = TestStore.Create(prefix: stopped.Prefix);

        await Task.Delay(TimeSpan.FromSeconds(1.5)); // kit-allow: test-sleep — scadenza misurata dal server Redis
        var again = await other.ReserveAsync();

        Assert.NotNull(again.Token);
    }

    [RealRedisFact]
    public async Task InstancesWithTheSamePrefix_ShareTheKeys_AndWithAnotherDoNot()
    {
        await using var first = TestStore.Create();
        await using var replica = TestStore.Create(prefix: first.Prefix);
        await using var otherApplication = TestStore.Create();
        await first.ReserveAsync();

        var seenByReplica = await replica.ReserveAsync();
        var seenByOther = await otherApplication.ReserveAsync();

        Assert.Null(seenByReplica.Token);
        Assert.NotNull(seenByOther.Token);
    }

    [RealRedisFact]
    public async Task ResponseOfAnExpiredReservation_IsNotSaved_AndIsLogged()
    {
        await using var redis = TestStore.Create();
        var first = await redis.Store.ReserveAsync("key", "alice", "print", TimeSpan.FromMilliseconds(500), CancellationToken.None);

        await Task.Delay(TimeSpan.FromSeconds(1)); // kit-allow: test-sleep — scadenza misurata dal server Redis
        await redis.CompleteAsync("key", first, TestStore.Response());

        Assert.Contains(redis.Messages, message => message.Contains("not saved", StringComparison.Ordinal));
    }

    [RealRedisFact]
    public async Task CancelledReservation_DoesNotKeepTheKey()
    {
        await using var redis = TestStore.Create();
        // La connessione è già aperta: l'annullamento arriva dopo l'invio dello script
        await redis.ReserveAsync("warm-up");
        using var cancellation = new CancellationTokenSource();

        var pending = redis.Store.ReserveAsync("key", "alice", "print", TimeSpan.FromHours(1), cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        var again = await redis.ReserveAsync();

        Assert.NotNull(again.Token);
    }

    [Fact]
    public async Task UnreachableServer_Throws()
    {
        var configuration = Configuration(("Redis:Host", "127.0.0.1"), ("Redis:Port", "1"), ("Redis:Password", "x"), ("Idempotency:KeyPrefix", "p:"));
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddEngineRedisIdempotencyStore(configuration)
            .AddEngineIdempotency(configuration)
            .BuildServiceProvider();
        var store = services.GetRequiredService<IIdempotencyStore>();

        await Assert.ThrowsAnyAsync<Exception>(
            () => store.ReserveAsync("key", "alice", "print", TimeSpan.FromHours(1), CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RedisStore_ReplacesTheMemoryStore_InAnyOrder(bool redisFirst)
    {
        var configuration = Configuration(("Redis:Host", "localhost"), ("Redis:Password", "x"), ("Idempotency:KeyPrefix", "p:"));
        var services = new ServiceCollection().AddLogging();
        if (redisFirst)
        {
            services.AddEngineRedisIdempotencyStore(configuration).AddEngineIdempotency(configuration);
        }
        else
        {
            services.AddEngineIdempotency(configuration).AddEngineRedisIdempotencyStore(configuration);
        }

        await using var provider = services.BuildServiceProvider();

        Assert.Equal("RedisIdempotencyStore", provider.GetRequiredService<IIdempotencyStore>().GetType().Name);
    }

    [Theory]
    [InlineData("Redis:Host", "")]
    [InlineData("Redis:Host", "not a host")]
    [InlineData("Redis:Port", "0")]
    [InlineData("Redis:Port", "65536")]
    [InlineData("Redis:Password", "")]
    [InlineData("Idempotency:KeyPrefix", " ")]
    public async Task InvalidSettings_FailAtStartup(string name, string value)
    {
        var builder = Builder(("Redis:Host", "localhost"), ("Redis:Password", "secret-value"), ("Idempotency:KeyPrefix", "p:"), (name, value));
        await using var app = builder.Build();
        app.UseEngineIdempotency();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => app.StartAsync());

        Assert.DoesNotContain("secret-value", exception.Message);
    }

    [Fact]
    public async Task UnknownRedisSetting_FailsAtStartup()
    {
        var builder = Builder(("Redis:Host", "localhost"), ("Redis:Password", "x"), ("Redis:UseTsl", "true"), ("Idempotency:KeyPrefix", "p:"));
        await using var app = builder.Build();
        app.UseEngineIdempotency();

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task SectionSharedWithTheCachePackage_IsAccepted()
    {
        var builder = Builder(("Redis:Host", "localhost"), ("Redis:Password", "x"), ("Redis:HealthCheckTimeoutSeconds", "3"), ("Idempotency:KeyPrefix", "p:"));
        await using var app = builder.Build();
        app.UseEngineIdempotency();

        await app.StartAsync();

        Assert.Equal("localhost:6379", app.Services.GetRequiredService<IOptions<IdempotencyRedisOptions>>().Value.ToString());
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(pair => pair.Key, pair => (string?)pair.Value))
            .Build();

    private static WebApplicationBuilder Builder(params (string Key, string Value)[] values)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        foreach (var (key, value) in values)
        {
            builder.Configuration[key] = value;
        }

        builder.Services.AddEngineIdempotency(builder.Configuration).AddEngineRedisIdempotencyStore(builder.Configuration);

        return builder;
    }
}
