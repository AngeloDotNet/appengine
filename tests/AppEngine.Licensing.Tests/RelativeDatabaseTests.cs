namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test con un file SQLite indicato con un percorso relativo, risolto nella cartella dell'eseguibile.
/// </summary>
public sealed class RelativeDatabaseTests : LicensingTestBase
{
    private readonly string name = $"relative-{Guid.NewGuid():N}.db";

    protected override void UseDatabase(DbContextOptionsBuilder options) => options.UseSqlite($"DataSource={name};Pooling=False");

    public override async Task DisposeAsync()
    {
        await base.DisposeAsync();
        File.Delete(Path.Combine(AppContext.BaseDirectory, name));
    }

    // La connessione aperta riporta il percorso completo: deve restare lo stesso database di quella chiusa
    [Fact]
    public async Task An_open_connection_is_the_same_database_as_a_closed_one()
    {
        await using var scope = Provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppContextForTests>().Database.OpenConnectionAsync();

        var admin = scope.ServiceProvider.GetRequiredService<ILicenseAdminService>();

        Assert.True((await admin.SavePlanAsync("pro", ["export"])).Success);
    }
}
