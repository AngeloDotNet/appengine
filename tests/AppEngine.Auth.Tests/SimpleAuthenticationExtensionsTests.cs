namespace AppEngine.Auth.Tests;

public class SimpleAuthenticationExtensionsTests
{
    [Fact]
    public void AddSimpleAuthentication_ResolvesJwtBearerService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:JwtBearer:SecurityKey"] = "unit-test-signing-key-with-at-least-32-bytes!!",
                ["JwtSettings:JwtBearer:ExpirationTime"] = "00:15:00",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSimpleAuthentication(configuration, "JwtSettings");
        using var provider = services.BuildServiceProvider(validateScopes: true);

        Assert.IsType<JwtBearerService>(provider.GetRequiredService<IJwtBearerService>());
    }
}
