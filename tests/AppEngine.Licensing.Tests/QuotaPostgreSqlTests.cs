using Npgsql;

namespace AppEngine.Licensing.Tests;

// Richiede un PostgreSQL vero, indicato con TestPostgreSql__ConnectionString; senza server risulta saltato (CLAUDE.md)
internal sealed class PostgreSqlFactAttribute : FactAttribute
{
    public const string Variable = "TestPostgreSql__ConnectionString";

    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"No PostgreSQL: set {Variable} to run this test."; // kit-allow: test-skip — il server è facoltativo, deciso dall'utente il 2026-12-29
        }
    }
}

/// <summary>
/// Posti e quote richiesti insieme su un server vero.
/// </summary>
public sealed class QuotaPostgreSqlTests : LicensingTestBase
{
    private readonly string? server = Environment.GetEnvironmentVariable(PostgreSqlFactAttribute.Variable);
    private readonly string database = $"AppEngineTests_{Guid.NewGuid():N}";

    protected override void UseDatabase(DbContextOptionsBuilder options)
        => options.UseNpgsql(new NpgsqlConnectionStringBuilder(server) { Database = database, Pooling = false }.ConnectionString);

    public override Task InitializeAsync() => string.IsNullOrWhiteSpace(server) ? Task.CompletedTask : base.InitializeAsync();

    public override async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(server))
        {
            return;
        }

        await using (var scope = Provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppContextForTests>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    [PostgreSqlFact]
    public async Task Seats_and_quotas_asked_together_stay_within_the_limits()
    {
        await PlanAsync(limit: 10, userLimit: 7);
        var id = await OrganizationAsync(2);

        var seats = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => Task.Run(() => AdminAsync(admin => admin.AssignSeatAsync(id, $"user-{i}")))));
        Assert.Equal(2, seats.Count(result => result.Success));

        var seated = seats.Select((result, i) => (result.Success, User: $"user-{i}")).Where(seat => seat.Success).Select(seat => seat.User).ToArray();
        var results = await Task.WhenAll(Enumerable.Range(0, 30).Select(i => Task.Run(() => ConsumeAsync(User(seated[i % 2])))));

        Assert.Equal(10, results.Count(result => result.Status == QuotaStatus.Granted));
    }
}
