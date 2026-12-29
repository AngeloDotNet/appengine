namespace AppEngine.Auth.Keycloak.Validators;

internal sealed class KeycloakSettingsValidator : IValidateOptions<KeycloakSettings>
{
    public ValidateOptionsResult Validate(string? name, KeycloakSettings options)
    {
        var failures = new List<string>();

        if (!Uri.TryCreate(options.Authority, UriKind.Absolute, out var authority)
            || (authority.Scheme != Uri.UriSchemeHttps && authority.Scheme != Uri.UriSchemeHttp))
        {
            failures.Add("Keycloak Authority must be the absolute address of the realm.");
        }
        else if (options.RequireHttpsMetadata && authority.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add("Keycloak Authority must use HTTPS, unless RequireHttpsMetadata is disabled.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Keycloak Audience is required.");
        }

        if (string.IsNullOrWhiteSpace(options.NameClaimType))
        {
            failures.Add("Keycloak NameClaimType is required.");
        }

        if (options.ClockSkew < TimeSpan.Zero)
        {
            failures.Add("Keycloak ClockSkew cannot be negative.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
