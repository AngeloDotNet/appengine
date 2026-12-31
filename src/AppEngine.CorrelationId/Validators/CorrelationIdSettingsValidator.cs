namespace AppEngine.CorrelationId.Validators;

internal sealed class CorrelationIdSettingsValidator : IValidateOptions<CorrelationIdSettings>
{
    // Caratteri ammessi in un nome di header (token, RFC 9110)
    private static readonly SearchValues<char> HeaderNameChars =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    // Intestazioni con un altro scopo: il middleware le sovrascriverebbe a ogni richiesta
    private static readonly HashSet<string> ReservedHeaderNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Connection", "Content-Length", "Content-Type", "Cookie", "Host", "Set-Cookie", "Transfer-Encoding"
    };

    public ValidateOptionsResult Validate(string? name, CorrelationIdSettings options)
    {
        var key = $"{CorrelationIdSettings.SectionName}:{nameof(options.HeaderName)}";
        if (string.IsNullOrEmpty(options.HeaderName) || options.HeaderName.AsSpan().ContainsAnyExcept(HeaderNameChars))
        {
            return ValidateOptionsResult.Fail($"{key} must be a valid header name.");
        }

        return ReservedHeaderNames.Contains(options.HeaderName)
            ? ValidateOptionsResult.Fail($"{key} cannot be a reserved header such as {options.HeaderName}.")
            : ValidateOptionsResult.Success;
    }
}
