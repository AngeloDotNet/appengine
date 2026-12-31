namespace AppEngine.HealthChecks.Validators;

internal sealed class HealthCheckSettingsValidator : IValidateOptions<HealthCheckSettings>
{
    // Limite di CancellationTokenSource.CancelAfter: oltre, ogni controllo fallirebbe con un errore
    private const int MaxTimeoutSeconds = 4_294_967;

    // Una chiave più corta si potrebbe indovinare per tentativi
    private const int MinApiKeyLength = 32;

    // Caratteri ammessi in un nome di header (token, RFC 9110)
    private static readonly SearchValues<char> HeaderNameChars =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    public ValidateOptionsResult Validate(string? name, HealthCheckSettings options)
    {
        var failures = new List<string>();

        CheckPath(options.LivePath, nameof(options.LivePath), failures);
        CheckPath(options.ReadyPath, nameof(options.ReadyPath), failures);

        if (string.Equals(options.LivePath?.TrimEnd('/'), options.ReadyPath?.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        {
            failures.Add($"{HealthCheckSettings.SectionName}: LivePath and ReadyPath must be different.");
        }

        if (options.DatabaseTimeoutSeconds is <= 0 or > MaxTimeoutSeconds)
        {
            failures.Add($"{HealthCheckSettings.SectionName}:{nameof(options.DatabaseTimeoutSeconds)} must be between 1 and {MaxTimeoutSeconds}.");
        }

        // Solo ASCII stampabile: con spazi o altri caratteri la chiave non arriverebbe mai uguale. Il valore non va nel messaggio
        if (options.ApiKey is { Length: > 0 } apiKey
            && (apiKey.Length < MinApiKeyLength || apiKey.AsSpan().ContainsAnyExceptInRange('!', '~')))
        {
            failures.Add($"{HealthCheckSettings.SectionName}:{nameof(options.ApiKey)} must be at least {MinApiKeyLength} printable ASCII characters, without spaces.");
        }

        if (string.IsNullOrEmpty(options.ApiKeyHeader) || options.ApiKeyHeader.AsSpan().ContainsAnyExcept(HeaderNameChars))
        {
            failures.Add($"{HealthCheckSettings.SectionName}:{nameof(options.ApiKeyHeader)} must be a valid header name.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    // Niente parametri di route: un percorso come /{*path} renderebbe anonima ogni richiesta
    private static void CheckPath(string? path, string property, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(path) || path[0] != '/' || path.Contains('{'))
        {
            failures.Add($"{HealthCheckSettings.SectionName}:{property} must start with '/' and contain no route parameters.");
        }
    }
}
