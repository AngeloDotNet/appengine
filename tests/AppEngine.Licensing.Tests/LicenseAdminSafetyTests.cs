using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test dell'amministrazione con scritture contemporanee e con un database che ignora le maiuscole.
/// </summary>
public sealed class LicenseAdminSafetyTests : LicensingTestBase
{
    private readonly BeforeUpdate interceptor = new();

    protected override void UseDatabase(DbContextOptionsBuilder options)
    {
        base.UseDatabase(options);
        options.AddInterceptors(interceptor);
    }

    // Il database si ricrea con la colonna degli utenti che non distingue le maiuscole, come il default di SQL Server
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await using var scope = Provider.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppContextForTests>().Database;
        var script = database.GenerateCreateScript().Replace("\"UserId\" TEXT", "\"UserId\" TEXT COLLATE NOCASE", StringComparison.Ordinal);
        await database.EnsureDeletedAsync();
        await database.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>().CreateAsync();
        await database.ExecuteSqlRawAsync(script);
    }

    [Fact]
    public async Task A_seat_of_a_user_that_differs_only_in_case_is_not_shared()
    {
        await PlanAsync();
        var id = await OrganizationAsync(2, "mario");

        Assert.False((await AdminAsync(admin => admin.AssignSeatAsync(id, "Mario"))).Success);
        Assert.False((await AdminAsync(admin => admin.RemoveSeatAsync(id, "Mario"))).Success);
        Assert.Contains("export", await FeaturesAsync(User("mario")));
    }

    // Un posto assegnato tra la lettura e il salvataggio non deve lasciare più posti occupati di quelli della licenza
    [Fact]
    public async Task Seats_cannot_be_reduced_below_the_ones_just_taken()
    {
        await PlanAsync();
        var id = await OrganizationAsync(3, "anna");
        interceptor.Action = () => AdminAsync(admin => admin.AssignSeatAsync(id, "bruno"));

        var result = await AdminAsync(admin => admin.UpdateLicenseAsync(id, Now.AddDays(-1), null, seats: 1));

        var license = (await AdminAsync(admin => admin.GetLicensesAsync(tenantId: Acme))).Content![0];
        Assert.False(result.Success);
        Assert.Equal((3, 2), (license.Seats, license.SeatsUsed));
    }

    // La factory dell'applicazione sceglie il database: un contesto creato senza di lei userebbe quello sbagliato
    [Fact]
    public async Task A_factory_that_chooses_the_database_is_followed()
    {
        var folder = Directory.CreateTempSubdirectory("licensing-factory-").FullName;
        DbContextOptions<AppContextForTests> Options(string name) => new DbContextOptionsBuilder<AppContextForTests>()
            .UseSqlite($"DataSource={Path.Combine(folder, name)};Pooling=False").Options;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppContextForTests>(options => options.UseSqlite($"DataSource={Path.Combine(folder, "a.db")};Pooling=False"));
        services.AddScoped(_ => new AppContextForTests(Options("b.db")));
        services.AddEngineLicensing<AppContextForTests>(new ConfigurationBuilder().Build());
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        var chosen = scope.ServiceProvider.GetRequiredService<AppContextForTests>();
        await chosen.Database.EnsureCreatedAsync();

        Assert.True((await scope.ServiceProvider.GetRequiredService<ILicenseAdminService>().SavePlanAsync("pro", ["export"])).Success);

        Assert.Equal(1, await chosen.Set<LicensePlan>().CountAsync());
        Directory.Delete(folder, recursive: true);
    }

    // Esegue una volta l'azione appena prima del primo aggiornamento di una licenza
    private sealed class BeforeUpdate : DbCommandInterceptor
    {
        public Func<Task>? Action { get; set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            await RunAsync(command);

            return result;
        }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await RunAsync(command);

            return result;
        }

        private async Task RunAsync(DbCommand command)
        {
            if (Action is { } action && command.CommandText.Contains("UPDATE", StringComparison.Ordinal))
            {
                Action = null;
                await action();
            }
        }
    }
}
