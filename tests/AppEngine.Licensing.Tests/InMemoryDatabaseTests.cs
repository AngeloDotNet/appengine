namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test con un database SQLite in memoria privato, diverso per ogni connessione.
/// </summary>
public sealed class InMemoryDatabaseTests : LicensingTestBase
{
    protected override void UseDatabase(DbContextOptionsBuilder options) => options.UseSqlite("DataSource=:memory:");

    // Il database della richiesta vive nella sua connessione: un contesto nuovo ne aprirebbe uno vuoto
    [Fact]
    public async Task An_open_private_database_is_reported_as_unreachable()
    {
        await using var scope = Provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppContextForTests>().Database.OpenConnectionAsync();

        var admin = scope.ServiceProvider.GetRequiredService<ILicenseAdminService>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => admin.SavePlanAsync("pro", ["export"]));

        Assert.StartsWith("Licensing cannot reach the database", error.Message);
    }
}
