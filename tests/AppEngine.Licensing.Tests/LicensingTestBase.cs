namespace AppEngine.Licensing.Tests;

/// <summary>
/// Base dei test: un database creato per il test e rimosso alla fine.
/// </summary>
public abstract class LicensingTestBase : IAsyncLifetime
{
    protected const string Reports = "reports";
    protected const string Acme = "acme";

    protected static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("licensing-").FullName;

    protected ServiceProvider Provider { get; private set; } = null!;

    protected FakeClock Clock { get; } = new() { Current = Now };

    protected virtual void UseDatabase(DbContextOptionsBuilder options)
        => options.UseSqlite($"DataSource={Path.Combine(folder, "licensing.db")};Pooling=False");

    public virtual async Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddDbContext<AppContextForTests>(UseDatabase);
        services.AddEngineLicensing<AppContextForTests>(new ConfigurationBuilder().Build());
        Provider = services.BuildServiceProvider(validateScopes: true);

        await using var scope = Provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppContextForTests>().Database.EnsureCreatedAsync();
    }

    public virtual async Task DisposeAsync()
    {
        await Provider.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    protected async Task<T> AdminAsync<T>(Func<ILicenseAdminService, Task<T>> action)
    {
        await using var scope = Provider.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<ILicenseAdminService>());
    }

    protected async Task<Guid> OrganizationAsync(int seats, params string[] users)
    {
        var id = (await AdminAsync(admin => admin.CreateOrganizationLicenseAsync("pro", Acme, seats, Now.AddDays(-1)))).Content;

        foreach (var user in users)
        {
            Assert.True((await AdminAsync(admin => admin.AssignSeatAsync(id, user))).Success);
        }

        return id;
    }

    protected async Task PlanAsync(long limit = 10, long? userLimit = null, QuotaPeriod period = QuotaPeriod.Month)
        => Assert.True((await AdminAsync(admin => admin.SavePlanAsync("pro", ["export"],
            [new PlanQuotaRequest(Reports, limit, period, userLimit)]))).Success);

    protected async Task<QuotaResult> ConsumeAsync(ClaimsPrincipal user, long amount = 1)
    {
        await using var scope = Provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IQuotaService>().ConsumeAsync(user, Reports, amount);
    }

    protected async Task<IReadOnlySet<string>> FeaturesAsync(ClaimsPrincipal user)
    {
        await using var scope = Provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ILicenseService>().GetFeaturesAsync(user);
    }

    protected static ClaimsPrincipal User(string id, string? tenant = Acme)
    {
        List<Claim> claims = [new("sub", id)];

        if (tenant is not null)
        {
            claims.Add(new Claim("tenant_id", tenant));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    protected sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Current { get; set; }

        public override DateTimeOffset GetUtcNow() => Current;
    }

    protected sealed class AppContextForTests(DbContextOptions<AppContextForTests> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLicensing();
    }
}
