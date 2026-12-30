namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test del nome del database con SQL Server: l'errore arriva prima di aprire la connessione.
/// </summary>
public sealed class LicensingDatabaseNameTests
{
    [Fact]
    public async Task Without_a_database_name_the_administration_is_refused()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<SqlServerContext>(options => options.UseSqlServer("Server=unused;Integrated Security=true"));
        services.AddEngineLicensing<SqlServerContext>(new ConfigurationBuilder().Build());
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<ILicenseAdminService>().SavePlanAsync("pro", ["export"]));

        Assert.Contains("Initial Catalog", error.Message);
    }

    private sealed class SqlServerContext(DbContextOptions<SqlServerContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLicensing();
    }
}
