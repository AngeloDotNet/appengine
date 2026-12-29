namespace AppEngine.EFCore.Tests.MultiTenancy;

public class ClaimsCurrentTenantTests
{
    private const string Tenant = "7b1f0c7e-1d0a-4d1c-9a2e-1f6b2a9c4e11";

    [Fact]
    public void ValidClaim_IsTheCurrentTenant()
    {
        var tenant = Create<Guid>("test", ("tenant_id", Tenant));

        Assert.True(tenant.HasTenant);
        Assert.Equal(Guid.Parse(Tenant), tenant.TenantId);
    }

    [Fact]
    public void ClaimType_CanBeChanged()
    {
        var tenant = Create<int>("test", "org", ("org", "42"));

        Assert.Equal(42, tenant.TenantId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-guid")]
    [InlineData("' OR 1=1 --")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void InvalidValue_MeansNoTenant(string value)
    {
        var tenant = Create<Guid>("test", ("tenant_id", value));

        Assert.False(tenant.HasTenant);
        Assert.Equal(Guid.Empty, tenant.TenantId);
    }

    [Fact]
    public void RepeatedClaim_MeansNoTenant() =>
        Assert.False(Create<string>("test", ("tenant_id", "a"), ("tenant_id", "b")).HasTenant);

    [Fact]
    public void UnauthenticatedUser_HasNoTenant() =>
        Assert.False(Create<string>(null, ("tenant_id", "a")).HasTenant);

    [Fact]
    public void NoHttpContext_HasNoTenant() =>
        Assert.False(new ClaimsCurrentTenant<string>(new HttpContextAccessor(), Microsoft.Extensions.Options.Options.Create(new TenantOptions())).HasTenant);

    [Fact]
    public void AddMultiTenancy_KeepsTheTenantOfTheApplication()
    {
        var services = new ServiceCollection();
        services.AddScoped<ICurrentTenant<Guid>, JobTenant>();
        services.AddMultiTenancy<Guid>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<JobTenant>(scope.ServiceProvider.GetRequiredService<ICurrentTenant<Guid>>());
        Assert.NotNull(scope.ServiceProvider.GetService<TenantSaveChangesInterceptor<Guid>>());
    }

    [Fact]
    public async Task AddMultiTenancy_EmptyClaimType_FailsAtStartup()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddMultiTenancy<Guid>(options => options.ClaimType = " ");
        using var host = builder.Build();

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    private static ClaimsCurrentTenant<T> Create<T>(string? authentication, params (string Type, string Value)[] claims)
        where T : IEquatable<T>, IParsable<T> => Create<T>(authentication, "tenant_id", claims);

    private static ClaimsCurrentTenant<T> Create<T>(string? authentication, string claimType, params (string Type, string Value)[] claims)
        where T : IEquatable<T>, IParsable<T>
    {
        var identity = new ClaimsIdentity(claims.Select(c => new Claim(c.Type, c.Value)), authentication);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };

        return new ClaimsCurrentTenant<T>(accessor, Microsoft.Extensions.Options.Options.Create(new TenantOptions { ClaimType = claimType }));
    }

    private sealed class JobTenant : ICurrentTenant<Guid>
    {
        public bool HasTenant => false;

        public Guid TenantId => default;
    }
}
