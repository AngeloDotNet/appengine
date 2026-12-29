namespace AppEngine.Auth.Keycloak.Options;

/// <summary>
/// Settings used to validate the access tokens of a Keycloak realm.
/// </summary>
public sealed class KeycloakSettings
{
    /// <summary>
    /// Gets or sets the address of the realm, for example <c>https://sso.example.com/realms/orders</c>.
    /// </summary>
    public string Authority { get; set; } = null!;

    /// <summary>
    /// Gets or sets the audience that the access tokens must have; it must be provided.
    /// </summary>
    public string Audience { get; set; } = null!;

    /// <summary>
    /// Gets or sets the client whose roles become roles of the user; <see cref="Audience"/> is used when not set.
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the realm must be reached over HTTPS. Turn it off only in development.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>
    /// Gets or sets the claim used as the name of the user.
    /// </summary>
    public string NameClaimType { get; set; } = "preferred_username";

    /// <summary>
    /// Gets or sets the tolerance applied when the expiration of a token is checked.
    /// </summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromSeconds(30);
}
