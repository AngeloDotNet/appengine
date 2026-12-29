namespace AppEngine.Auth.Options;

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

        // Senza una durata positiva i token non avrebbero una scadenza reale
        if (options.ExpirationTime is null || options.ExpirationTime <= TimeSpan.Zero)
        {
            failures.Add($"{nameof(JwtBearerSettings.ExpirationTime)} is required and must be greater than zero.");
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

        // Una chiave HMAC corta si indovina offline: la lunghezza minima segue l'algoritmo. Il messaggio non riporta mai il valore della chiave.
        var minimumKeyBytes = MinimumHmacKeyBytes(options.Algorithm);

        if (minimumKeyBytes > 0 && !string.IsNullOrWhiteSpace(options.SecurityKey) && Encoding.UTF8.GetByteCount(options.SecurityKey) < minimumKeyBytes)
        {
            failures.Add($"{nameof(JwtBearerSettings.SecurityKey)} must be at least {minimumKeyBytes} bytes for {options.Algorithm}.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    // Lunghezza minima in byte per gli algoritmi HMAC (RFC 7518, sezione 3.2): 32 per HS256 come minimo del progetto, più lunga per HS384 e HS512. Zero per gli altri algoritmi.
    private static int MinimumHmacKeyBytes(string? algorithm) => algorithm switch
    {
        SecurityAlgorithms.HmacSha256 => 32,
        SecurityAlgorithms.HmacSha384 => 48,
        SecurityAlgorithms.HmacSha512 => 64,
        _ => 0,
    };
}
