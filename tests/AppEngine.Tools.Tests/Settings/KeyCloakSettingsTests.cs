using AppEngine.Tools.Extensions;
using AppEngine.Tools.Settings;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;

namespace AppEngine.Tools.Tests.Settings;

public class KeyCloakSettingsTests
{
    [Fact]
    public void AddOpenApiKeyCloakSettings_ReadsSectionAndBuildsOpenIdEndpoints()
    {
        var configuration = CreateConfiguration();

        var settings = KeyCloakSettings.AddOpenApiKeyCloakSettings(configuration);

        Assert.Equal("oauth2", settings.Name);
        Assert.Equal("https://auth.example.test", settings.BaseUrl);
        Assert.Equal("app", settings.Realm);
        Assert.Equal("https://auth.example.test/realms/app/protocol/openid-connect/auth", settings.AuthorizationUrl);
        Assert.Equal("https://auth.example.test/realms/app/protocol/openid-connect/token", settings.TokenUrl);
        Assert.Equal("Read access", settings.Scopes["read"]);
    }

    [Fact]
    public void AddKeyCloakAuthentication_ValidSettings_DoesNotThrow()
    {
        var settings = KeyCloakSettings.AddOpenApiKeyCloakSettings(CreateConfiguration());
        var options = new OpenApiOptions();

        var exception = Record.Exception(() => options.AddKeyCloakAuthentication(settings));

        Assert.Null(exception);
    }

    [Fact]
    public void AddKeyCloakAuthentication_NullSettings_ThrowsArgumentNullException()
    {
        var options = new OpenApiOptions();

        Assert.Throws<ArgumentNullException>(() => options.AddKeyCloakAuthentication(null!));
    }

    // Crea una configurazione in memoria con la sezione Keycloak usata dall'applicazione.
    private static IConfiguration CreateConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Keycloak:Name"] = "oauth2",
            ["Keycloak:BaseUrl"] = "https://auth.example.test",
            ["Keycloak:Realm"] = "app",
            ["Keycloak:Scopes:read"] = "Read access",
        })
        .Build();

    [Fact]
    public void AddOpenApiKeyCloakSettings_MissingKeys_KeepsTheDefaults()
    {
        var settings = KeyCloakSettings.AddOpenApiKeyCloakSettings(new ConfigurationBuilder().Build());

        Assert.Equal("OAuth2", settings.Name);
        Assert.Equal(string.Empty, settings.BaseUrl);
        Assert.Equal(string.Empty, settings.Realm);
        Assert.Empty(settings.Scopes);
    }
}
