using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AppEngine.Permissions.Tests;

/// <summary>
/// Test con un database per tenant: la connessione si sceglie per ogni richiesta, con uno stato dello scope.
/// </summary>
public sealed class PermissionPerTenantDatabaseTests : IAsyncLifetime
{
    private const string Read = "orders.read";

    private readonly string folder = Directory.CreateTempSubdirectory("permissions-tenants-").FullName;
    private ServiceProvider provider = null!;

    public async Task InitializeAsync()
    {
        provider = Build();

        foreach (var name in new[] { "a", "b" })
        {
            await using var scope = Request(name);
            await scope.ServiceProvider.GetRequiredService<TenantContext>().Database.EnsureCreatedAsync();
            Assert.True((await Admin(scope).CreatePermissionAsync(Read)).Success);
        }
    }

    public async Task DisposeAsync()
    {
        await provider.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_grant_in_one_database_is_not_seen_in_the_other()
    {
        Assert.Empty(await PermissionsOfAnnaAsync("b"));

        await using (var scope = Request("a"))
        {
            Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a"));
        Assert.Empty(await PermissionsOfAnnaAsync("b"));
    }

    // La prima lettura va in cache: l'altro database non deve riceverla
    [Fact]
    public async Task The_cache_of_one_database_does_not_answer_for_the_other()
    {
        await using (var scope = Request("a"))
        {
            Assert.True((await Admin(scope).GrantToRoleAsync("sales", Read)).Success);
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a"));
        Assert.Empty(await PermissionsOfAnnaAsync("b"));

        await using (var scope = Request("a"))
        {
            Assert.True((await Admin(scope).RevokeFromRoleAsync("sales", Read)).Success);
        }

        Assert.Empty(await PermissionsOfAnnaAsync("a"));
    }

    // Il database cambiato a mano sul contesto della richiesta non si può ricostruire: meglio un errore che scrivere altrove
    [Fact]
    public async Task A_database_changed_on_the_context_of_the_request_stops_the_administration()
    {
        await using var scope = Request("a");
        scope.ServiceProvider.GetRequiredService<TenantContext>().Database.SetConnectionString($"DataSource={PathOf("b")};Pooling=False");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Admin(scope).GrantToUserAsync("anna", Read));

        Assert.Empty(await PermissionsOfAnnaAsync("a"));
    }

    // Con la stessa chiave per i due database la cache è una sola: prova che vale la chiave registrata dall'applicazione
    [Fact]
    public async Task The_custom_database_key_is_the_one_that_scopes_the_cache()
    {
        await using var custom = Build(services => services.AddSingleton<IPermissionDatabaseKey>(new FixedKey("shared")));
        await using (var scope = custom.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = "a";
            Assert.True((await Admin(scope).GrantToRoleAsync("sales", Read)).Success);
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a", custom));
        Assert.Equal([Read], await PermissionsOfAnnaAsync("b", custom));
    }

    [Fact]
    public async Task Deleting_a_permission_clears_the_cache_of_its_database()
    {
        await using (var scope = Request("a"))
        {
            Assert.True((await Admin(scope).GrantToRoleAsync("sales", Read)).Success);
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a"));

        await using (var scope = Request("a"))
        {
            Assert.True((await Admin(scope).DeletePermissionAsync(Read)).Success);
        }

        Assert.Empty(await PermissionsOfAnnaAsync("a"));
    }

    // Un contesto che solo il container sa costruire continua a funzionare
    [Fact]
    public async Task A_context_built_by_a_factory_is_still_administered()
    {
        await using var custom = Build(services => services.AddScoped(request => new TenantContext(
            new DbContextOptionsBuilder<TenantContext>().UseSqlite($"DataSource={PathOf("a")};Pooling=False").Options,
            "built by the application")), addContext: false);
        await using var scope = custom.CreateAsyncScope();

        Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
        Assert.Equal([Read], await PermissionsOfAnnaAsync("a"));
    }

    // Ciò che la factory fa dopo la costruzione (tenant, interceptor, eventi) non va perso
    [Fact]
    public async Task What_the_factory_adds_to_the_context_is_kept_by_the_administration()
    {
        var saves = 0;
        await using var custom = Build(services =>
        {
            services.AddDbContext<TenantContext>(options => options.UseSqlite($"DataSource={PathOf("a")};Pooling=False"));
            services.AddScoped(request =>
            {
                var context = new TenantContext(request.GetRequiredService<DbContextOptions<TenantContext>>());
                context.SavingChanges += (_, _) => saves++;

                return context;
            });
        }, addContext: false);
        await using var scope = custom.CreateAsyncScope();

        Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);

        Assert.Equal(1, saves);
    }

    // La factory non si può ripetere sullo stato della richiesta: meglio un errore che scrivere altrove
    [Fact]
    public async Task A_factory_that_chooses_the_database_for_each_request_stops_the_administration()
    {
        await using var custom = Build(services => services.AddScoped(request =>
            new TenantContext(request.GetRequiredService<DbContextOptions<TenantContext>>())));
        await using var scope = custom.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = "a";

        await Assert.ThrowsAsync<InvalidOperationException>(() => Admin(scope).GrantToUserAsync("anna", Read));

        Assert.False(await scope.ServiceProvider.GetRequiredService<TenantContext>().Set<UserAssignment>().AnyAsync());
    }

    // La transazione di chi chiama non deve trascinare con sé la modifica dell'amministrazione
    [Fact]
    public async Task A_shared_connection_does_not_put_the_administration_in_the_transaction_of_the_caller()
    {
        await using var custom = Build(services =>
        {
            services.AddScoped<DbConnection>(_ => new SqliteConnection($"DataSource={PathOf("a")};Pooling=False"));
            services.AddDbContext<TenantContext>((request, options) => options.UseSqlite(request.GetRequiredService<DbConnection>()));
        }, addContext: false);
        await using var scope = custom.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TenantContext>();
        await context.Database.OpenConnectionAsync();

        // Differita: non blocca il database, che SQLite altrimenti riserva a chi ha aperto la transazione
        await using (var transaction = ((SqliteConnection)context.Database.GetDbConnection()).BeginTransaction(deferred: true))
        {
            await context.Database.UseTransactionAsync(transaction);
            Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
            await transaction.RollbackAsync();
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a"));
    }

    // Senza una chiave valida non si scrive: dopo il salvataggio la cache non si potrebbe più pulire
    [Fact]
    public async Task An_empty_database_key_stops_the_administration_before_saving()
    {
        await using var custom = Build(services => services.AddSingleton<IPermissionDatabaseKey>(new FixedKey("")));
        await using var scope = custom.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = "a";

        await Assert.ThrowsAsync<ArgumentException>(() => Admin(scope).GrantToUserAsync("anna", Read));

        Assert.False(await scope.ServiceProvider.GetRequiredService<TenantContext>().Set<UserAssignment>().AnyAsync());
    }

    // La connessione aperta riporta il percorso completo: la chiave non deve cambiare, o l'amministrazione si ferma
    [Fact]
    public async Task An_open_connection_has_the_same_key_as_a_closed_one()
    {
        await using var relative = await RelativeDatabaseAsync();
        await using var scope = relative.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TenantContext>().Database.OpenConnectionAsync();

        Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
    }

    // Letti a connessione aperta e revocati a connessione chiusa: la revoca deve svuotare la stessa voce di cache
    [Fact]
    public async Task A_revoke_clears_what_was_cached_with_an_open_connection()
    {
        await using var relative = await RelativeDatabaseAsync();

        await using (var scope = relative.Services.CreateAsyncScope())
        {
            Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a", relative.Services, open: true));

        await using (var scope = relative.Services.CreateAsyncScope())
        {
            Assert.True((await Admin(scope).RemoveFromUserAsync("anna", Read)).Success);
        }

        Assert.Empty(await PermissionsOfAnnaAsync("a", relative.Services, open: true));
    }

    // Con due sinonimi nella stringa SQLite usa l'ultimo: la chiave non deve fermarsi al primo e unire due database
    [Fact]
    public async Task A_file_named_by_a_second_keyword_has_its_own_cache()
    {
        await using var custom = Build(services => services.AddDbContext<TenantContext>((request, options) => options.UseSqlite(
            $"DataSource={PathOf("base")};Filename={PathOf(request.GetRequiredService<SelectedDatabase>().Name)};Pooling=False")), addContext: false);
        await using (var scope = custom.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = "a";
            Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
        }

        Assert.Equal([Read], await PermissionsOfAnnaAsync("a", custom));
        Assert.Empty(await PermissionsOfAnnaAsync("b", custom));
    }

    // La factory dell'applicazione sceglie il database: un contesto creato senza di lei userebbe quello sbagliato
    [Fact]
    public async Task A_factory_that_chooses_the_database_is_followed()
    {
        await using var custom = Build(services =>
        {
            services.AddDbContext<TenantContext>(options => options.UseSqlite($"DataSource={PathOf("a")};Pooling=False"));
            services.AddScoped(_ => new TenantContext(
                new DbContextOptionsBuilder<TenantContext>().UseSqlite($"DataSource={PathOf("b")};Pooling=False").Options));
        }, addContext: false);
        await using var scope = custom.CreateAsyncScope();

        Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
        Assert.Equal([Read], await PermissionsOfAnnaAsync("b"));
        Assert.Empty(await PermissionsOfAnnaAsync("a"));
    }

    // Stesso database ma schema scelto dalla richiesta: il nuovo scope non lo conosce e non deve scrivere altrove
    [Fact]
    public async Task A_schema_chosen_by_a_factory_stops_the_administration()
    {
        await using var custom = Build(services =>
        {
            services.AddDbContext<TenantContext>(options => options.UseSqlite($"DataSource={PathOf("a")};Pooling=False")
                .ReplaceService<IModelCacheKeyFactory, SchemaModelKey>());
            services.AddScoped(request => new TenantContext(request.GetRequiredService<DbContextOptions<TenantContext>>())
            {
                Schema = request.GetRequiredService<SelectedDatabase>().Name
            });
        }, addContext: false);
        await using var scope = custom.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = "acme";

        await Assert.ThrowsAsync<InvalidOperationException>(() => Admin(scope).GrantToUserAsync("anna", Read));

        Assert.False(await scope.ServiceProvider.GetRequiredService<TenantContext>().Set<UserAssignment>().AnyAsync());
    }

    private ServiceProvider Build(Action<IServiceCollection>? configure = null, bool addContext = true)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Caching:Permissions:CacheKeyPrefix"] = "tenants:",
            ["Caching:Permissions:DefaultEntryOptions:Duration"] = "00:10:00"
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<SelectedDatabase>();

        if (addContext)
        {
            services.AddDbContext<TenantContext>((request, options) => options
                .UseSqlite($"DataSource={PathOf(request.GetRequiredService<SelectedDatabase>().Name)};Pooling=False"));
        }

        configure?.Invoke(services);
        services.AddEnginePermissions<TenantContext>(configuration);

        return services.BuildServiceProvider(validateScopes: true);
    }

    // Un nome di file senza cartella: SQLite lo risolve in quella dell'eseguibile, su ogni sistema
    private async Task<RelativeDatabase> RelativeDatabaseAsync()
    {
        var name = $"relative-{Guid.NewGuid():N}.db";
        var services = Build(services => services.AddDbContext<TenantContext>(options
            => options.UseSqlite($"DataSource={name};Pooling=False")), addContext: false);

        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TenantContext>().Database.EnsureCreatedAsync();
        Assert.True((await Admin(scope).CreatePermissionAsync(Read)).Success);

        return new RelativeDatabase(services, Path.Combine(AppContext.BaseDirectory, name));
    }

    private sealed record RelativeDatabase(ServiceProvider Services, string File) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Services.DisposeAsync();
            System.IO.File.Delete(File);
        }
    }

    private string PathOf(string name) => Path.Combine(folder, $"{name}.db");

    private AsyncServiceScope Request(string database)
    {
        var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = database;

        return scope;
    }

    private static IPermissionAdminService Admin(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<IPermissionAdminService>();

    private async Task<string[]> PermissionsOfAnnaAsync(string database, ServiceProvider? from = null, bool open = false)
    {
        await using var scope = (from ?? provider).CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = database;

        if (open)
        {
            await scope.ServiceProvider.GetRequiredService<TenantContext>().Database.OpenConnectionAsync();
        }

        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "anna"), new Claim(ClaimTypes.Role, "sales")], "test"));

        return [.. await scope.ServiceProvider.GetRequiredService<IPermissionService>().GetPermissionsAsync(user)];
    }

    // Quello che un middleware ricaverebbe dal tenant della richiesta
    private sealed class SelectedDatabase
    {
        public string Name { get; set; } = "none";
    }

    private sealed class FixedKey(string key) : IPermissionDatabaseKey
    {
        public string GetKey(DbContext context) => key;
    }

    private sealed class SchemaModelKey : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) => (context.GetType(), ((TenantContext)context).Schema, designTime);
    }

    private sealed class TenantContext : DbContext
    {
        public TenantContext(DbContextOptions<TenantContext> options) : base(options)
        {
        }

        // Usato solo dalla registrazione con factory: il container non sa fornire il testo
        public TenantContext(DbContextOptions<TenantContext> options, string origin) : base(options) => Origin = origin;

        public string? Origin { get; }

        public string? Schema { get; init; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}
