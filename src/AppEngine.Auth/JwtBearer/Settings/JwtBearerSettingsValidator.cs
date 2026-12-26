using Microsoft.Extensions.Options;

namespace AppEngine.Auth.JwtBearer.Settings;

/// <summary>
/// Validates <see cref="JwtBearerSettings"/> when the application starts.
/// </summary>
public sealed class JwtBearerSettingsValidator : IValidateOptions<JwtBearerSettings>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, JwtBearerSettings options)
    {
        // Ogni valore non valido produce un messaggio, così l'errore all'avvio li elenca tutti
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.SchemeName))
        {
            failures.Add($"{nameof(JwtBearerSettings.SchemeName)} is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SecurityKey))
        {
            failures.Add($"{nameof(JwtBearerSettings.SecurityKey)} is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Algorithm))
        {
            failures.Add($"{nameof(JwtBearerSettings.Algorithm)} is required.");
        }

        if (string.IsNullOrWhiteSpace(options.NameClaimType))
        {
            failures.Add($"{nameof(JwtBearerSettings.NameClaimType)} is required.");
        }

        if (string.IsNullOrWhiteSpace(options.RoleClaimType))
        {
            failures.Add($"{nameof(JwtBearerSettings.RoleClaimType)} is required.");
        }

        // Una tolleranza negativa renderebbe i token validi prima del loro orario di emissione
        if (options.ClockSkew < TimeSpan.Zero)
        {
            failures.Add($"{nameof(JwtBearerSettings.ClockSkew)} must not be negative.");
        }

        if (options.MaxTokenSizeBytes <= 0)
        {
            failures.Add($"{nameof(JwtBearerSettings.MaxTokenSizeBytes)} must be greater than zero.");
        }

        if (options.MaxClaims <= 0)
        {
            failures.Add($"{nameof(JwtBearerSettings.MaxClaims)} must be greater than zero.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
