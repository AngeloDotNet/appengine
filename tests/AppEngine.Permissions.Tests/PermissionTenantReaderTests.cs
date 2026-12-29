namespace AppEngine.Permissions.Tests;

public sealed class PermissionTenantReaderTests
{
    [Theory]
    [InlineData("tid", "http://schemas.microsoft.com/identity/claims/tenantid")]
    [InlineData("idp", "http://schemas.microsoft.com/identity/claims/identityprovider")]
    [InlineData("group", "http://schemas.xmlsoap.org/claims/Group")]
    [InlineData("groupsid", "http://schemas.microsoft.com/ws/2008/06/identity/claims/groupsid")]
    [InlineData("Tid", "http://schemas.microsoft.com/identity/claims/tenantid")]
    public void A_claim_renamed_by_the_token_handler_is_still_read(string configured, string renamed)
    {
        Assert.True(Read(configured, new Claim(renamed, "a"), out var tenantId));
        Assert.Equal("a", tenantId);
    }

    [Fact]
    public void Two_different_values_under_the_two_names_are_rejected()
    {
        Assert.False(Read("tid", new Claim("tid", "a"), out _,
            new Claim("http://schemas.microsoft.com/identity/claims/tenantid", "b")));
    }

    [Fact]
    public void The_same_value_under_the_two_names_is_accepted()
    {
        Assert.True(Read("tid", new Claim("tid", "a"), out var tenantId,
            new Claim("http://schemas.microsoft.com/identity/claims/tenantid", "a")));
        Assert.Equal("a", tenantId);
    }

    [Fact]
    public void The_renamed_form_of_another_claim_is_ignored()
    {
        Assert.True(Read("tenant_id", new Claim("http://schemas.microsoft.com/identity/claims/tenantid", "a"), out var tenantId));
        Assert.Null(tenantId);
    }

    private static bool Read(string claimType, Claim claim, out string? tenantId, params Claim[] others)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Permissions:TenantClaimType"] = claimType,
                ["Caching:Permissions:CacheKeyPrefix"] = "permissions:"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<DbContext>(options => options.UseSqlite("DataSource=:memory:"));
        services.AddEnginePermissions<DbContext>(configuration);
        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IPermissionTenantReader>()
            .TryGetTenant(new ClaimsPrincipal(new ClaimsIdentity([claim, .. others], "test")), out tenantId);
    }
}
