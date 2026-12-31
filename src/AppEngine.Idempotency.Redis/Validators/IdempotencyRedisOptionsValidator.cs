namespace AppEngine.Idempotency.Redis.Validators;

// I messaggi non riportano mai i valori configurati
internal sealed class IdempotencyRedisOptionsValidator : IValidateOptions<IdempotencyRedisOptions>
{
    public ValidateOptionsResult Validate(string? name, IdempotencyRedisOptions options)
    {
        List<string> errors = [];

        Require(Uri.CheckHostName(options.Host) != UriHostNameType.Unknown, nameof(options.Host), "is required and must be a host name or an address");
        Require(options.Port is > 0 and <= ushort.MaxValue, nameof(options.Port), "must be between 1 and 65535");
        Require(!string.IsNullOrWhiteSpace(options.Password), nameof(options.Password), "is required");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);

        void Require(bool valid, string property, string problem)
        {
            if (!valid)
            {
                errors.Add($"{IdempotencyRedisOptions.SectionName}:{property} {problem}.");
            }
        }
    }
}
