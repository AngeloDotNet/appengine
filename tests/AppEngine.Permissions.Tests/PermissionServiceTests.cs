namespace AppEngine.Permissions.Tests;

public sealed class PermissionServiceTests : IAsyncLifetime
{
    private const string Read = "orders.read";
    private const string Delete = "orders.delete";

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppContextDb>();
        await context.Database.EnsureCreatedAsync();
        context.AddRange(new PermissionDefinition { Code = Read }, new PermissionDefinition { Code = Delete });
        await context.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await connection.DisposeAsync();

    [Fact]
    public async Task Without_assignments_everything_is_denied()
    {
        Assert.Empty(await PermissionsOf(User("anna", ["sales"])));
    }

    [Fact]
    public async Task Role_and_user_grants_are_added_up()
    {
        await SaveAsync(Role("sales", Read), Grant("anna", Delete));

        Assert.Equal([Delete, Read], (await PermissionsOf(User("anna", ["sales"]))).Order());
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("a", "")]
    [InlineData("", "a")]
    public async Task A_denial_wins_over_every_grant(string grantTenant, string denialTenant)
    {
        await SaveAsync(Role("sales", Delete, grantTenant), Deny("anna", Delete, denialTenant));

        Assert.Empty(await PermissionsOf(User("anna", ["sales"], "a")));
    }

    [Fact]
    public async Task A_denial_wins_over_a_grant_to_the_same_user()
    {
        await SaveAsync(Grant("anna", Delete, "a"), Deny("anna", Delete));

        Assert.Empty(await PermissionsOf(User("anna", tenant: "a")));
    }

    [Fact]
    public async Task An_assignment_of_a_tenant_is_not_valid_in_another_one()
    {
        await SaveAsync(Role("sales", Read, "a"), Grant("anna", Delete, "a"));

        Assert.Equal([Delete, Read], (await PermissionsOf(User("anna", ["sales"], "a"))).Order());
        Assert.Empty(await PermissionsOf(User("anna", ["sales"], "b")));
        Assert.Empty(await PermissionsOf(User("anna", ["sales"])));
    }

    [Fact]
    public async Task A_denial_of_a_tenant_does_not_apply_to_another_one()
    {
        await SaveAsync(Role("sales", Delete), Deny("anna", Delete, "a"));

        Assert.Empty(await PermissionsOf(User("anna", ["sales"], "a")));
        Assert.Equal([Delete], await PermissionsOf(User("anna", ["sales"], "b")));
    }

    [Fact]
    public async Task Names_and_codes_are_compared_exactly()
    {
        await SaveAsync(Role("Sales", Read), Grant("Anna", Delete));

        Assert.Empty(await PermissionsOf(User("anna", ["sales"])));
        Assert.False(await HasAsync(User("Anna", ["Sales"]), "Orders.Read"));
        Assert.True(await HasAsync(User("Anna", ["Sales"]), Read));
    }

    [Fact]
    public async Task An_anonymous_principal_has_no_permission()
    {
        await SaveAsync(Role("sales", Read), Grant("anna", Delete));
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "anna"), new Claim(ClaimTypes.Role, "sales")]));

        Assert.Empty(await PermissionsOf(anonymous));
    }

    [Fact]
    public async Task Without_the_user_claim_everything_is_denied()
    {
        await SaveAsync(Role("sales", Read));

        Assert.Empty(await PermissionsOf(Principal(new Claim(ClaimTypes.Role, "sales"))));
    }

    [Theory]
    [InlineData("sub", "anna", "marco")]
    [InlineData("tenant_id", "a", "b")]
    [InlineData("tenant_id", "a", "")]
    public async Task An_ambiguous_claim_denies_everything(string type, string first, string second)
    {
        await SaveAsync(Role("sales", Read));
        var claims = new List<Claim> { new(ClaimTypes.Role, "sales"), new(type, first), new(type, second) };
        if (type != "sub")
        {
            claims.Add(new Claim("sub", "anna"));
        }

        Assert.Empty(await PermissionsOf(Principal([.. claims])));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("anna\r\nadmin")]
    [InlineData("anna\0")]
    public async Task A_malformed_identifier_denies_everything(string value)
    {
        await SaveAsync(Role("sales", Read));

        Assert.Empty(await PermissionsOf(User(value, ["sales"])));
        Assert.Empty(await PermissionsOf(User("anna", ["sales"], value)));
    }

    [Fact]
    public async Task An_identifier_longer_than_its_column_denies_everything()
    {
        await SaveAsync(Role("sales", Read));

        Assert.Empty(await PermissionsOf(User(new string('u', 129), ["sales"])));
        Assert.Empty(await PermissionsOf(User("anna", ["sales"], new string('t', 65))));
    }

    [Theory]
    [InlineData("sales' OR '1'='1")]
    [InlineData("sales:admin")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("../sales")]
    public async Task A_hostile_role_name_grants_nothing(string role)
    {
        await SaveAsync(Role("sales", Read));

        Assert.Empty(await PermissionsOf(User("anna", [role])));
    }

    [Fact]
    public async Task The_name_identifier_replaces_a_missing_sub()
    {
        await SaveAsync(Grant("anna", Delete));

        Assert.Equal([Delete], await PermissionsOf(Principal(new Claim(ClaimTypes.NameIdentifier, "anna"))));
        Assert.Empty(await PermissionsOf(Principal(new Claim("sub", "marco"), new Claim(ClaimTypes.NameIdentifier, "anna"))));
    }

    [Fact]
    public async Task A_configured_user_claim_is_the_only_one_read()
    {
        await SaveAsync(Grant("anna", Delete));
        var settings = new Dictionary<string, string?> { ["Permissions:UserIdClaimType"] = "uid" };

        Assert.Equal([Delete], await PermissionsOf(Principal(new Claim("uid", "anna")), settings));
        Assert.Empty(await PermissionsOf(Principal(new Claim(ClaimTypes.NameIdentifier, "anna")), settings));
        Assert.Empty(await PermissionsOf(Principal(new Claim("sub", "anna")), settings));
    }

    [Fact]
    public async Task The_tenant_reader_can_be_replaced()
    {
        await SaveAsync(Grant("anna", Delete, "fixed"));
        await using var provider = BuildProvider(configure: services => services.AddSingleton<IPermissionTenantReader>(new FixedTenant("fixed")));
        await using var scope = provider.CreateAsyncScope();

        var permissions = await scope.ServiceProvider.GetRequiredService<IPermissionService>().GetPermissionsAsync(User("anna"));

        Assert.Equal([Delete], permissions);
    }

    [Fact]
    public async Task Assignments_are_read_from_the_cache_until_their_duration()
    {
        await SaveAsync(Role("sales", Read));
        await using var provider = BuildProvider();

        Assert.True(await HasAsync(provider, User("anna", ["sales"]), Read));
        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppContextDb>().Set<RoleAssignment>().ExecuteDeleteAsync();
        }

        Assert.True(await HasAsync(provider, User("anna", ["sales"]), Read));
        await provider.GetRequiredService<IFusionCacheProvider>().GetCache("Permissions").ClearAsync();
        Assert.False(await HasAsync(provider, User("anna", ["sales"]), Read));
    }

    [Theory]
    [InlineData("Permissions:UserIdClaimType")]
    [InlineData("Permissions:TenantClaimType")]
    public void A_blank_claim_type_is_rejected(string key)
    {
        using var provider = BuildProvider(new Dictionary<string, string?> { [key] = " " });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<PermissionOptions>>().Value);
    }

    private ServiceProvider BuildProvider(Dictionary<string, string?>? settings = null, Action<IServiceCollection>? configure = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Caching:Permissions:CacheKeyPrefix"] = "permissions:",
                ["Caching:Permissions:DefaultEntryOptions:Duration"] = "00:05:00"
            })
            .AddInMemoryCollection(settings ?? [])
            .Build();

        var services = new ServiceCollection();
        services.AddDbContext<AppContextDb>(options => options.UseSqlite(connection));
        services.AddEnginePermissions<AppContextDb>(configuration);
        configure?.Invoke(services);

        return services.BuildServiceProvider(validateScopes: true);
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppContextDb>();
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    private async Task<IReadOnlySet<string>> PermissionsOf(ClaimsPrincipal user, Dictionary<string, string?>? settings = null)
    {
        await using var provider = BuildProvider(settings);
        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IPermissionService>().GetPermissionsAsync(user);
    }

    private async Task<bool> HasAsync(ClaimsPrincipal user, string code)
    {
        await using var provider = BuildProvider();

        return await HasAsync(provider, user, code);
    }

    private static async Task<bool> HasAsync(ServiceProvider provider, ClaimsPrincipal user, string code)
    {
        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IPermissionService>().HasPermissionAsync(user, code);
    }

    private static ClaimsPrincipal User(string id, string[]? roles = null, string? tenant = null)
    {
        var claims = new List<Claim> { new("sub", id) };
        claims.AddRange((roles ?? []).Select(role => new Claim(ClaimTypes.Role, role)));
        if (tenant is not null)
        {
            claims.Add(new Claim("tenant_id", tenant));
        }

        return Principal([.. claims]);
    }

    private static ClaimsPrincipal Principal(params Claim[] claims) => new(new ClaimsIdentity(claims, "test"));

    private static RoleAssignment Role(string role, string code, string tenant = PermissionTenant.Any)
        => new() { RoleName = role, PermissionCode = code, TenantId = tenant };

    private static UserAssignment Grant(string user, string code, string tenant = PermissionTenant.Any)
        => new() { UserId = user, PermissionCode = code, TenantId = tenant, IsGranted = true };

    private static UserAssignment Deny(string user, string code, string tenant = PermissionTenant.Any)
        => new() { UserId = user, PermissionCode = code, TenantId = tenant, IsGranted = false };

    private sealed class FixedTenant(string tenant) : IPermissionTenantReader
    {
        public bool TryGetTenant(ClaimsPrincipal user, out string? tenantId)
        {
            tenantId = tenant;
            return true;
        }
    }

    private sealed class AppContextDb(DbContextOptions<AppContextDb> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}
