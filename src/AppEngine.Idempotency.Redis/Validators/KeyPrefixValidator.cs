namespace AppEngine.Idempotency.Redis.Validators;

// Su un server condiviso, senza prefisso, due applicazioni leggerebbero le chiavi l'una dell'altra
internal sealed class KeyPrefixValidator : IValidateOptions<IdempotencySettings>
{
    public ValidateOptionsResult Validate(string? name, IdempotencySettings options)
        => string.IsNullOrWhiteSpace(options.KeyPrefix)
            ? ValidateOptionsResult.Fail($"{IdempotencySettings.SectionName}:{nameof(options.KeyPrefix)} is required with the Redis store.")
            : ValidateOptionsResult.Success;
}
