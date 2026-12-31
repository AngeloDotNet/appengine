namespace AppEngine.CorrelationId.Validators;

internal sealed class CorrelationIdSettingsValidator : IValidateOptions<CorrelationIdSettings>
{
    // Caratteri ammessi in un nome di header (token, RFC 9110)
    private static readonly SearchValues<char> HeaderNameChars =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    public ValidateOptionsResult Validate(string? name, CorrelationIdSettings options)
        => string.IsNullOrEmpty(options.HeaderName) || options.HeaderName.AsSpan().ContainsAnyExcept(HeaderNameChars)
            ? ValidateOptionsResult.Fail($"{CorrelationIdSettings.SectionName}:{nameof(options.HeaderName)} must be a valid header name.")
            : ValidateOptionsResult.Success;
}
