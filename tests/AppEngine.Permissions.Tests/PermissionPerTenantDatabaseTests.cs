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

    // La chiave personalizzata serve quando server e database coincidono: qui deve essere quella in uso
    [Fact]
    public async Task A_custom_database_key_separates_the_cache()
    {
        var keys = new RecordingKey();
        await using var custom = Build(services => services.AddSingleton<IPermissionDatabaseKey>(keys));
        await using var scope = custom.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = "a";

        Assert.True((await Admin(scope).GrantToRoleAsync("sales", Read)).Success);

        Assert.True(keys.Calls > 0);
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

    // La connessione aperta riporta il percorso completo: la chiave non deve cambiare, o la revoca non svuota la cache
    [Fact]
    public async Task An_open_connection_has_the_same_key_as_a_closed_one()
    {
        var relative = Path.GetRelativePath(Environment.CurrentDirectory, PathOf("a"));
        await using var custom = Build(services => services.AddDbContext<TenantContext>(options
            => options.UseSqlite($"DataSource={relative};Pooling=False")), addContext: false);
        await using var scope = custom.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TenantContext>().Database.OpenConnectionAsync();

        Assert.True((await Admin(scope).GrantToUserAsync("anna", Read)).Success);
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

    private string PathOf(string name) => Path.Combine(folder, $"{name}.db");

    private AsyncServiceScope Request(string database)
    {
        var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<SelectedDatabase>().Name = database;

        return scope;
    }

    private static IPermissionAdminService Admin(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<IPermissionAdminService>();

    private async Task<string[]> PermissionsOfAnnaAsync(string database)
    {
        await using var scope = Request(database);
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "anna"), new Claim(ClaimTypes.Role, "sales")], "test"));

        return [.. await scope.ServiceProvider.GetRequiredService<IPermissionService>().GetPermissionsAsync(user)];
    }

    // Quello che un middleware ricaverebbe dal tenant della richiesta
    private sealed class SelectedDatabase
    {
        public string Name { get; set; } = "none";
    }

    private sealed class RecordingKey : IPermissionDatabaseKey
    {
        public int Calls { get; private set; }

        public string GetKey(DbContext context)
        {
            Calls++;

            return context.Database.GetDbConnection().DataSource;
        }
    }

    private sealed class TenantContext : DbContext
    {
        public TenantContext(DbContextOptions<TenantContext> options) : base(options)
        {
        }

        // Usato solo dalla registrazione con factory: il container non sa fornire il testo
        public TenantContext(DbContextOptions<TenantContext> options, string origin) : base(options) => Origin = origin;

        public string? Origin { get; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}
