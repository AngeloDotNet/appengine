namespace AppEngine.Permissions.Tests;

public sealed class PermissionAdminServiceTests : IAsyncLifetime
{
    private const string Read = "orders.read";
    private const string Delete = "orders.delete";

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly PausedRead paused = new();
    private readonly PausedDelete pausedDelete = new();
    private ServiceProvider provider = null!;
    private AsyncServiceScope scope;
    private IPermissionAdminService admin = null!;
    private bool ignoreCase;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        Build(ignoreCase: false);
        await CreateDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task Permissions_are_created_listed_updated_and_deleted()
    {
        Assert.True((await admin.CreatePermissionAsync("reports:read", "Reports")).Success);
        Assert.True((await admin.UpdatePermissionAsync("reports:read", "All reports")).Success);

        var page = (await admin.GetPermissionsAsync(2, 2)).Content!;
        Assert.Equal(3, page.TotalCount);
        Assert.Equal([new PermissionResponse("reports:read", "All reports")], page.Items);

        Assert.True((await admin.DeletePermissionAsync("reports:read")).Success);
        Assert.Equal(2, (await admin.GetPermissionsAsync()).Content!.TotalCount);
    }

    [Fact]
    public async Task An_existing_permission_is_not_created_again()
    {
        AssertFailure(FailureReason.Conflict, await admin.CreatePermissionAsync(Read));
    }

    [Fact]
    public async Task What_does_not_exist_is_not_found()
    {
        AssertFailure(FailureReason.NotFound, await admin.UpdatePermissionAsync("missing", null));
        AssertFailure(FailureReason.NotFound, await admin.DeletePermissionAsync("missing"));
        AssertFailure(FailureReason.NotFound, await admin.GrantToRoleAsync("sales", "missing"));
        AssertFailure(FailureReason.NotFound, await admin.GrantToUserAsync("anna", "missing"));
        AssertFailure(FailureReason.NotFound, await admin.DenyToUserAsync("anna", "missing"));
        AssertFailure(FailureReason.NotFound, await admin.RevokeFromRoleAsync("sales", Read));
        AssertFailure(FailureReason.NotFound, await admin.RemoveFromUserAsync("anna", Read));
    }

    [Fact]
    public async Task A_change_is_effective_at_once()
    {
        Assert.Empty(await PermissionsOfAnnaAsync());

        await admin.GrantToRoleAsync("sales", Read);
        Assert.Equal([Read], await PermissionsOfAnnaAsync());

        await admin.RevokeFromRoleAsync("sales", Read);
        Assert.Empty(await PermissionsOfAnnaAsync());

        await admin.GrantToUserAsync("anna", Delete);
        Assert.Equal([Delete], await PermissionsOfAnnaAsync());

        await admin.DenyToUserAsync("anna", Delete);
        Assert.Empty(await PermissionsOfAnnaAsync());

        await admin.RemoveFromUserAsync("anna", Delete);
        await admin.GrantToRoleAsync("sales", Delete);
        Assert.Equal([Delete], await PermissionsOfAnnaAsync());
    }

    [Fact]
    public async Task Deleting_a_permission_removes_it_from_the_cache_too()
    {
        await admin.GrantToRoleAsync("sales", Read);
        await admin.GrantToUserAsync("anna", Delete);
        Assert.Equal(2, (await PermissionsOfAnnaAsync()).Count);

        await admin.DeletePermissionAsync(Read);
        await admin.DeletePermissionAsync(Delete);

        Assert.Empty(await PermissionsOfAnnaAsync());
    }

    [Fact]
    public async Task Assignments_are_listed_with_their_tenant()
    {
        await admin.GrantToRoleAsync("sales", Read);
        await admin.GrantToRoleAsync("sales", Read, "a");
        await admin.GrantToRoleAsync("sales", Read, "a");
        await admin.GrantToUserAsync("anna", Delete, "a");
        await admin.DenyToUserAsync("anna", Delete, "a");

        Assert.Equal([new RolePermissionResponse(Read, null), new RolePermissionResponse(Read, "a")],
            (await admin.GetRolePermissionsAsync("sales")).Content!.Items);
        Assert.Equal([new UserPermissionResponse(Delete, "a", false)], (await admin.GetUserPermissionsAsync("anna")).Content!.Items);
        Assert.Empty((await admin.GetRolePermissionsAsync("nobody")).Content!.Items!);
    }

    [Fact]
    public async Task A_revocation_concerns_only_its_tenant()
    {
        await admin.GrantToRoleAsync("sales", Read);
        await admin.GrantToRoleAsync("sales", Read, "a");

        Assert.True((await admin.RevokeFromRoleAsync("sales", Read, "a")).Success);

        Assert.Equal([new RolePermissionResponse(Read, null)], (await admin.GetRolePermissionsAsync("sales")).Content!.Items);
        AssertFailure(FailureReason.NotFound, await admin.RevokeFromRoleAsync("sales", Read, "a"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("orders read")]
    [InlineData("orders/read")]
    [InlineData("ordеrs.read")] // la "e" è cirillica
    [InlineData("orders.read\n")]
    [InlineData("orders';DROP TABLE Permissions;--")]
    [InlineData("<script>")]
    public async Task A_malicious_code_is_rejected(string? code)
    {
        AssertInvalid(PermissionErrorKeys.Code, await admin.CreatePermissionAsync(code!));
        AssertInvalid(PermissionErrorKeys.Code, await admin.UpdatePermissionAsync(code!, null));
        AssertInvalid(PermissionErrorKeys.Code, await admin.DeletePermissionAsync(code!));
        AssertInvalid(PermissionErrorKeys.Code, await admin.GrantToRoleAsync("sales", code!));
        AssertInvalid(PermissionErrorKeys.Code, await admin.RemoveFromUserAsync("anna", code!));
    }

    [Fact]
    public async Task Too_long_values_are_rejected()
    {
        AssertInvalid(PermissionErrorKeys.Code, await admin.CreatePermissionAsync(new string('a', 129)));
        AssertInvalid(PermissionErrorKeys.Description, await admin.CreatePermissionAsync("a", new string('a', 513)));
        AssertInvalid(PermissionErrorKeys.Role, await admin.GrantToRoleAsync(new string('a', 129), Read));
        AssertInvalid(PermissionErrorKeys.User, await admin.GrantToUserAsync(new string('a', 129), Read));
        AssertInvalid(PermissionErrorKeys.Tenant, await admin.GrantToRoleAsync("sales", Read, new string('a', 65)));
        Assert.True((await admin.CreatePermissionAsync(new string('a', 128), new string('a', 512))).Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a\0b")]
    public async Task A_malformed_subject_or_tenant_is_rejected(string value)
    {
        AssertInvalid(PermissionErrorKeys.Role, await admin.GrantToRoleAsync(value, Read));
        AssertInvalid(PermissionErrorKeys.User, await admin.DenyToUserAsync(value, Read));
        // Una stringa vuota non deve diventare un'assegnazione valida in tutti i tenant
        AssertInvalid(PermissionErrorKeys.Tenant, await admin.GrantToRoleAsync("sales", Read, value));
        AssertInvalid(PermissionErrorKeys.Tenant, await admin.GrantToUserAsync("anna", Read, value));
        AssertInvalid(PermissionErrorKeys.Role, await admin.GetRolePermissionsAsync(value));
        AssertInvalid(PermissionErrorKeys.User, await admin.GetUserPermissionsAsync(value));
    }

    [Fact]
    public async Task An_injection_in_a_name_stays_a_name()
    {
        const string name = "x' OR '1'='1";
        await admin.GrantToRoleAsync("sales", Read);

        Assert.Empty((await admin.GetRolePermissionsAsync(name)).Content!.Items!);
        AssertFailure(FailureReason.NotFound, await admin.RevokeFromRoleAsync(name, Read));
        Assert.Equal([Read], await PermissionsOfAnnaAsync());
    }

    [Fact]
    public async Task Pages_are_numbered_from_one()
    {
        await admin.CreatePermissionAsync("a.first");
        await admin.CreatePermissionAsync("a.second");
        await admin.GrantToRoleAsync("sales", "a.first");
        await admin.GrantToRoleAsync("sales", "a.second");

        var permissions = (await admin.GetPermissionsAsync(2, 1)).Content!;
        var assignments = (await admin.GetRolePermissionsAsync("sales", 2, 1)).Content!;

        Assert.Equal(2, permissions.PageNumber);
        Assert.Equal("a.second", Assert.Single(permissions.Items).Code);
        Assert.Equal(2, assignments.PageNumber);
        Assert.Equal("a.second", Assert.Single(assignments.Items).PermissionCode);
        Assert.False(assignments.HasNextPage);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task A_page_out_of_range_is_rejected(int pageNumber, int pageSize)
    {
        AssertInvalid(PermissionErrorKeys.Paging, await admin.GetPermissionsAsync(pageNumber, pageSize));
        AssertInvalid(PermissionErrorKeys.Paging, await admin.GetRolePermissionsAsync("sales", pageNumber, pageSize));
        AssertInvalid(PermissionErrorKeys.Paging, await admin.GetUserPermissionsAsync("anna", pageNumber, pageSize));
    }

    [Fact]
    public async Task A_database_that_ignores_case_does_not_accept_a_differently_written_value()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
        Build(ignoreCase: true);
        await using (var reset = provider.CreateAsyncScope())
        {
            await reset.ServiceProvider.GetRequiredService<AppContextDb>().Database.EnsureDeletedAsync();
        }

        await CreateDatabaseAsync();
        await admin.GrantToRoleAsync("sales", Delete);
        await admin.DenyToUserAsync("Anna", Delete);

        AssertFailure(FailureReason.Conflict, await admin.CreatePermissionAsync("Orders.Delete"));
        AssertFailure(FailureReason.NotFound, await admin.DenyToUserAsync("anna", "Orders.Delete"));
        AssertFailure(FailureReason.NotFound, await admin.DeletePermissionAsync("Orders.Delete"));
        AssertFailure(FailureReason.Conflict, await admin.GrantToRoleAsync("Sales", Delete));
        AssertFailure(FailureReason.Conflict, await admin.DenyToUserAsync("anna", Delete));
        AssertFailure(FailureReason.NotFound, await admin.RevokeFromRoleAsync("Sales", Delete));
        AssertFailure(FailureReason.NotFound, await admin.RemoveFromUserAsync("anna", Delete));
        Assert.Empty((await admin.GetRolePermissionsAsync("Sales")).Content!.Items!);
    }

    [Fact]
    public async Task Deleting_clears_every_spelling_that_the_database_considers_equal()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
        Build(ignoreCase: true);
        await using (var reset = provider.CreateAsyncScope())
        {
            await reset.ServiceProvider.GetRequiredService<AppContextDb>().Database.EnsureDeletedAsync();
        }

        await CreateDatabaseAsync();
        await admin.GrantToUserAsync("ANNA", Read, "a");
        await admin.GrantToUserAsync("anna", Read);
        await admin.GrantToRoleAsync("SALES", Delete, "a");
        await admin.GrantToRoleAsync("sales", Delete);
        Assert.Equal(2, (await PermissionsOfAnnaAsync()).Count);

        await admin.DeletePermissionAsync(Read);
        await admin.DeletePermissionAsync(Delete);

        Assert.Empty(await PermissionsOfAnnaAsync());
    }

    [Fact]
    public async Task A_read_in_progress_does_not_bring_back_a_revoked_permission()
    {
        await admin.GrantToRoleAsync("sales", Read);
        paused.Arm("RolePermissions");

        var reading = Task.Run(PermissionsOfAnnaAsync);
        await paused.Reached.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True((await admin.RevokeFromRoleAsync("sales", Read)).Success);
        paused.Release.SetResult();
        await reading;

        Assert.Empty(await PermissionsOfAnnaAsync());
    }

    [Fact]
    public async Task A_context_without_tracking_still_saves_the_changes()
    {
        await RebuildAsync(noTracking: true);
        await admin.GrantToUserAsync("anna", Delete);

        Assert.True((await admin.DenyToUserAsync("anna", Delete)).Success);
        Assert.True((await admin.UpdatePermissionAsync(Delete, "Removes orders")).Success);

        Assert.Empty(await PermissionsOfAnnaAsync());
        Assert.Contains(new PermissionResponse(Delete, "Removes orders"), (await admin.GetPermissionsAsync()).Content!.Items!);
    }

    [Fact]
    public async Task An_eager_refresh_is_not_started_in_the_background()
    {
        // La soglia è l'1% di un minuto: l'attesa la supera senza far scadere la voce
        await RebuildAsync(eagerRefreshThreshold: "0.01", duration: "00:01:00");
        // Il servizio resta vivo: così una lettura in background avrebbe il DbContext ancora aperto e si vedrebbe
        var permissions = scope.ServiceProvider.GetRequiredService<IPermissionService>();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "anna"), new Claim(ClaimTypes.Role, "sales")], "test"));
        await permissions.GetPermissionsAsync(user);
        await Task.Delay(TimeSpan.FromSeconds(1)); // kit-allow: test-wait — la soglia di FusionCache dipende dal tempo reale
        paused.Arm("RolePermissions");

        await permissions.GetPermissionsAsync(user);

        await Assert.ThrowsAsync<TimeoutException>(() => paused.Reached.Task.WaitAsync(TimeSpan.FromMilliseconds(500)));
        paused.Release.SetResult();
    }

    [Fact]
    public async Task A_grant_made_while_its_permission_is_deleted_does_not_stay_in_cache()
    {
        pausedDelete.Arm();
        var deleting = Task.Run(() => admin.DeletePermissionAsync(Read));
        await pausedDelete.Reached.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True((await admin.GrantToRoleAsync("sales", Read)).Success);
        Assert.Equal([Read], await PermissionsOfAnnaAsync());
        pausedDelete.Release.SetResult();
        Assert.True((await deleting).Success);

        Assert.Empty(await PermissionsOfAnnaAsync());
    }

    private async Task RebuildAsync(bool noTracking = false, string? eagerRefreshThreshold = null, string duration = "00:05:00")
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
        Build(ignoreCase: false, noTracking, eagerRefreshThreshold, duration);
    }

    // Ferma la prima cancellazione prima che arrivi al database
    private sealed class PausedDelete : DbCommandInterceptor
    {
        private bool armed;

        public TaskCompletionSource Reached { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Arm() => armed = true;

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            await PauseAsync(command);
            return result;
        }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await PauseAsync(command);
            return result;
        }

        private async Task PauseAsync(DbCommand command)
        {
            if (armed && command.CommandText.Contains("DELETE FROM", StringComparison.Ordinal))
            {
                armed = false;
                Reached.SetResult();
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(10));
            }
        }
    }

    private void Build(bool ignoreCase, bool noTracking = false, string? eagerRefreshThreshold = null, string duration = "00:05:00")
    {
        this.ignoreCase = ignoreCase;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Caching:Permissions:CacheKeyPrefix"] = "permissions:",
                ["Caching:Permissions:DefaultEntryOptions:Duration"] = duration,
                ["Caching:Permissions:DefaultEntryOptions:EagerRefreshThreshold"] = eagerRefreshThreshold
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Collation(ignoreCase));
        services.AddDbContext<AppContextDb>(options => options.UseSqlite(connection).AddInterceptors(paused, pausedDelete)
            .UseQueryTrackingBehavior(noTracking ? QueryTrackingBehavior.NoTracking : QueryTrackingBehavior.TrackAll)
            .ReplaceService<IModelCacheKeyFactory, CollationModelCacheKeyFactory>());
        services.AddEnginePermissions<AppContextDb>(configuration);
        provider = services.BuildServiceProvider();
        scope = provider.CreateAsyncScope();
        admin = scope.ServiceProvider.GetRequiredService<IPermissionAdminService>();
    }

    private async Task CreateDatabaseAsync()
    {
        await using var setup = provider.CreateAsyncScope();
        await setup.ServiceProvider.GetRequiredService<AppContextDb>().Database.EnsureCreatedAsync();
        var service = setup.ServiceProvider.GetRequiredService<IPermissionAdminService>();
        Assert.True((await service.CreatePermissionAsync(Read)).Success, $"ignoreCase: {ignoreCase}");
        Assert.True((await service.CreatePermissionAsync(Delete)).Success);
    }

    private async Task<IReadOnlySet<string>> PermissionsOfAnnaAsync()
    {
        await using var request = provider.CreateAsyncScope();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "anna"), new Claim(ClaimTypes.Role, "sales")], "test"));

        return await request.ServiceProvider.GetRequiredService<IPermissionService>().GetPermissionsAsync(user);
    }

    private static void AssertFailure(FailureReason reason, Result result)
    {
        Assert.False(result.Success);
        Assert.Equal(reason, result.FailureReason);
    }

    private static void AssertInvalid(string key, Result result)
    {
        AssertFailure(FailureReason.Validation, result);
        Assert.Contains(result.ValidationErrors, error => error.Message == key);
    }

    private static void AssertInvalid<T>(string key, Result<T> result)
    {
        Assert.False(result.Success);
        Assert.Contains(result.ValidationErrors, error => error.Message == key);
    }

    private sealed record Collation(bool IgnoreCase);

    private sealed class AppContextDb(DbContextOptions<AppContextDb> options, Collation collation) : DbContext(options)
    {
        public bool IgnoreCase => collation.IgnoreCase;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.AddPermissions();

            if (!IgnoreCase)
            {
                return;
            }

            // Come SQL Server con le impostazioni predefinite
            foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties())
                .Where(property => property.ClrType == typeof(string)))
            {
                property.SetCollation("NOCASE");
            }
        }
    }

    private sealed class CollationModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) => (context.GetType(), ((AppContextDb)context).IgnoreCase, designTime);
    }

    // Ferma la prima lettura della tabella indicata dopo che il database ha risposto
    private sealed class PausedRead : DbCommandInterceptor
    {
        private string? table;

        public TaskCompletionSource Reached { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Arm(string name) => table = name;

        public override InterceptionResult DataReaderDisposing(DbCommand command, DataReaderDisposingEventData eventData,
            InterceptionResult result)
        {
            if (table is not null && command.CommandText.Contains(table, StringComparison.Ordinal))
            {
                table = null;
                Reached.SetResult();
                // Il blocco è voluto: la lettura gira in un thread a parte e riparte solo dopo la revoca
                Release.Task.Wait(TimeSpan.FromSeconds(10));
            }

            return result;
        }
    }
}
