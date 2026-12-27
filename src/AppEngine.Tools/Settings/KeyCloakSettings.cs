using Microsoft.Extensions.Configuration;
using Microsoft.OpenApi;

namespace AppEngine.Tools.Settings;

/// <summary>
/// Settings of the Keycloak server used for the OAuth2 authentication of the API documentation.
/// </summary>
public class KeyCloakSettings
{
    /// <summary>
    /// Gets or sets the name of the security scheme.
    /// </summary>
    public string Name { get; set; } = nameof(SecuritySchemeType.OAuth2);
    /// <summary>
    /// Gets or sets the base address of the Keycloak server.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the name of the realm.
    /// </summary>
    public string Realm { get; set; } = string.Empty;
    /// <summary>
    /// Gets the OpenID Connect authorization endpoint of the realm.
    /// </summary>
    public string AuthorizationUrl => $"{BaseUrl}/realms/{Realm}/protocol/openid-connect/auth";
    /// <summary>
    /// Gets the OpenID Connect token endpoint of the realm.
    /// </summary>
    public string TokenUrl => $"{BaseUrl}/realms/{Realm}/protocol/openid-connect/token";
    /// <summary>
    /// Gets or sets the scopes, mapped to their descriptions.
    /// </summary>
    public Dictionary<string, string> Scopes { get; set; } = [];

    /// <summary>
    /// Reads the Keycloak settings from the configuration.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The Keycloak settings.</returns>
    public static KeyCloakSettings AddOpenApiKeyCloakSettings(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return new KeyCloakSettings
        {
            Name = configuration["Keycloak:Name"] ?? nameof(SecuritySchemeType.OAuth2),
            BaseUrl = configuration["Keycloak:BaseUrl"] ?? string.Empty,
            Realm = configuration["Keycloak:Realm"] ?? string.Empty,
            Scopes = configuration.GetSection("Keycloak:Scopes").Get<Dictionary<string, string>>() ?? []
        };
    }
}