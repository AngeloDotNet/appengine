namespace AppEngine.Idempotency.Validators;

internal sealed class IdempotencySettingsValidator : IValidateOptions<IdempotencySettings>
{
    private const int MaxLifetimeHours = 30 * 24;
    private const int MaxBodyLimit = 100 * 1024 * 1024;

    // Caratteri ammessi in un nome di header (token, RFC 9110)
    private static readonly SearchValues<char> HeaderNameChars =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    // Intestazioni con un altro scopo: non possono portare la chiave
    private static readonly HashSet<string> ReservedHeaderNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Connection", "Content-Length", "Content-Type", "Cookie", "Host", "Set-Cookie", "Transfer-Encoding"
    };

    // Ripetute su una risposta salvata darebbero un cookie vecchio o romperebbero il messaggio
    private static readonly HashSet<string> NeverReplayedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Content-Encoding", "Content-Length", "Keep-Alive", "Set-Cookie", "Set-Cookie2", "Trailer", "Transfer-Encoding", "Upgrade"
    };

    public ValidateOptionsResult Validate(string? name, IdempotencySettings options)
    {
        var failures = new List<string>();

        if (!IsHeaderName(options.HeaderName) || ReservedHeaderNames.Contains(options.HeaderName))
        {
            failures.Add($"{Key(nameof(options.HeaderName))} must be a valid header name that is not reserved.");
        }

        if (options.KeyLifetimeHours is < 1 or > MaxLifetimeHours)
        {
            failures.Add($"{Key(nameof(options.KeyLifetimeHours))} must be between 1 and {MaxLifetimeHours}.");
        }

        if (options.MaxResponseBodyBytes is < 0 or > MaxBodyLimit)
        {
            failures.Add($"{Key(nameof(options.MaxResponseBodyBytes))} must be between 0 and {MaxBodyLimit}.");
        }

        if (options.MemoryStoreMaxBytes < 1)
        {
            failures.Add($"{Key(nameof(options.MemoryStoreMaxBytes))} must be greater than 0.");
        }

        if (options.MaxStoredBytesPerUser < 1)
        {
            failures.Add($"{Key(nameof(options.MaxStoredBytesPerUser))} must be greater than 0.");
        }

        if (options.ReservationSeconds is < 1 or > 3600)
        {
            failures.Add($"{Key(nameof(options.ReservationSeconds))} must be between 1 and 3600.");
        }

        if (options.ScopeClaimTypes.Any(string.IsNullOrWhiteSpace))
        {
            failures.Add($"{Key(nameof(options.ScopeClaimTypes))} cannot contain empty values.");
        }

        if (options.ScopeHeaderNames.Any(header => !IsHeaderName(header)))
        {
            failures.Add($"{Key(nameof(options.ScopeHeaderNames))} accepts valid header names.");
        }

        if (options.AdditionalReplayedHeaders.Any(header => !IsHeaderName(header) || NeverReplayedHeaders.Contains(header)))
        {
            failures.Add($"{Key(nameof(options.AdditionalReplayedHeaders))} accepts valid header names, except {string.Join(", ", NeverReplayedHeaders)}.");
        }

        return failures.Count > 0 ? ValidateOptionsResult.Fail(failures) : ValidateOptionsResult.Success;
    }

    private static bool IsHeaderName(string? value)
        => !string.IsNullOrEmpty(value) && !value.AsSpan().ContainsAnyExcept(HeaderNameChars);

    private static string Key(string property) => $"{IdempotencySettings.SectionName}:{property}";
}
