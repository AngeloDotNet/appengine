using Microsoft.Data.Sqlite;

namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test con la connessione registrata nella DI e condivisa dai contesti della richiesta.
/// </summary>
public sealed class SharedConnectionTests : IAsyncLifetime
{
    private readonly string folder = Directory.CreateTempSubdirectory("licensing-").FullName;

    private ServiceProvider provider = null!;

    public async Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => new SqliteConnection($"DataSource={Path.Combine(folder, "shared.db")};Pooling=False"));
        services.AddDbContext<SharedContext>((request, options) => options.UseSqlite(request.GetRequiredService<SqliteConnection>()));
        services.AddEngineLicensing<SharedContext>(new ConfigurationBuilder().Build());
        provider = services.BuildServiceProvider(validateScopes: true);

        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SharedContext>().Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await provider.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    // Sulla connessione del chiamante il lavoro finirebbe nella sua transazione, e il suo rollback lo annullerebbe
    [Fact]
    public async Task The_rollback_of_the_caller_does_not_undo_the_administration()
    {
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<SharedContext>();
            await context.Database.OpenConnectionAsync();

            // Differita: non blocca il database, che SQLite altrimenti riserva a chi ha aperto la transazione
            await using var transaction = ((SqliteConnection)context.Database.GetDbConnection()).BeginTransaction(deferred: true);
            await context.Database.UseTransactionAsync(transaction);

            var admin = scope.ServiceProvider.GetRequiredService<ILicenseAdminService>();
            Assert.True((await admin.SavePlanAsync("pro", ["export"])).Success);

            await transaction.RollbackAsync();
        }

        await using var check = provider.CreateAsyncScope();

        Assert.True(await check.ServiceProvider.GetRequiredService<SharedContext>().Set<LicensePlan>().AnyAsync());
    }

    private sealed class SharedContext(DbContextOptions<SharedContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLicensing();
    }
}
