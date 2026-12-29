namespace AppEngine.Permissions.Tests;

/// <summary>
/// Test del nome del database con SQL Server: non serve un server, la connessione non viene aperta.
/// </summary>
public sealed class PermissionDatabaseNameTests
{
    [Fact]
    public void Without_a_database_name_the_key_is_refused()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Key("Server=unused;Integrated Security=true"));

        Assert.Contains("Initial Catalog", error.Message);
    }

    [Theory]
    [InlineData("Server=unused;Initial Catalog=Shop")]
    [InlineData("Server=unused;database=Shop")]
    public void With_a_database_name_the_key_contains_it(string connectionString)
        => Assert.Equal("unused\nShop", Key(connectionString));

    private static string Key(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<SqlServerContext>(options => options.UseSqlServer(connectionString));
        services.AddEnginePermissions<SqlServerContext>(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        return scope.ServiceProvider.GetRequiredService<IPermissionDatabaseKey>()
            .GetKey(scope.ServiceProvider.GetRequiredService<SqlServerContext>());
    }

    private sealed class SqlServerContext(DbContextOptions<SqlServerContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}
