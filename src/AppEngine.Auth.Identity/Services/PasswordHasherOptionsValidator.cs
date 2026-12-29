namespace AppEngine.Auth.Identity.Services;

// Il formato V2 ignora il numero di iterazioni (usa 1.000 iterazioni di PBKDF2-SHA1): va rifiutato insieme ai valori bassi
internal sealed class PasswordHasherOptionsValidator : IValidateOptions<PasswordHasherOptions>
{
    // OWASP Password Storage Cheat Sheet, PBKDF2-HMAC-SHA512 (letta il 2026-12-28)
    public const int MinIterations = 220_000;

    public ValidateOptionsResult Validate(string? name, PasswordHasherOptions options)
        => options.CompatibilityMode != PasswordHasherCompatibilityMode.IdentityV3
            ? ValidateOptionsResult.Fail("PasswordHasherOptions.CompatibilityMode must be IdentityV3.")
            : options.IterationCount < MinIterations
                ? ValidateOptionsResult.Fail($"PasswordHasherOptions.IterationCount must be at least {MinIterations}.")
                : ValidateOptionsResult.Success;
}
