namespace AppEngine.OpenApi.Options;

/// <summary>
/// Settings of the Swagger UI.
/// </summary>
public sealed class SwaggerSettings
{
    /// <summary>
    /// Gets or sets a value indicating whether the Swagger endpoints require authentication.
    /// </summary>
    public bool RequireAuthentication { get; set; }
    /// <summary>
    /// Gets or sets the user name expected by the basic authentication.
    /// </summary>
    public string? UserName { get; set; }
    /// <summary>
    /// Gets or sets the password expected by the basic authentication.
    /// </summary>
    public string? Password { get; set; }
    /// <summary>
    /// Gets a value indicating whether both the user name and the password are set.
    /// </summary>
    internal bool HasCredentials => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrWhiteSpace(Password);
    /// <summary>
    /// Gets or sets a value indicating whether Keycloak is used to authenticate in the Swagger UI.
    /// </summary>
    public bool UseKeyCloakAuth { get; set; }
    /// <summary>
    /// Gets or sets the Keycloak client identifier used by the Swagger UI.
    /// </summary>
    public string? KeyCloakClientId { get; set; }
}