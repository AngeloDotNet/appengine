namespace AppEngine.Caching.Redis.Validators;

/// <summary>
/// Validates the Redis connection at startup. The messages never include the configured values.
/// </summary>
internal sealed class RedisConnectionOptionsValidator : IValidateOptions<RedisConnectionOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, RedisConnectionOptions options)
    {
        List<string> errors = [];

        Require(Uri.CheckHostName(options.Host) != UriHostNameType.Unknown, nameof(options.Host), "is required and must be a host name or an address");
        Require(options.Port is > 0 and <= ushort.MaxValue, nameof(options.Port), "must be between 1 and 65535");
        Require(!string.IsNullOrWhiteSpace(options.Password), nameof(options.Password), "is required");
        // 4_294_967 secondi è il massimo che i timer del framework accettano
        Require(options.HealthCheckTimeoutSeconds is > 0 and <= 4_294_967, nameof(options.HealthCheckTimeoutSeconds), "must be between 1 and 4294967");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);

        void Require(bool valid, string property, string problem)
        {
            if (!valid)
            {
                errors.Add($"{RedisConnectionOptions.SectionName}:{property} {problem}.");
            }
        }
    }
}
