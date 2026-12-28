namespace AppEngine.Caching.Validators;

/// <summary>
/// Validates the options of the engine cache at startup.
/// </summary>
internal sealed class FusionCacheOptionsValidator(
    string optionsName,
    string path,
    Func<IConfigurationSection?> section,
    IReadOnlyCollection<DistributedSupport> support) : IValidateOptions<FusionCacheOptions>
{
    public ValidateOptionsResult Validate(string? name, FusionCacheOptions options)
    {
        if (name != optionsName)
        {
            return ValidateOptionsResult.Skip;
        }

        List<string> errors = [];

        if (string.IsNullOrWhiteSpace(options.CacheKeyPrefix))
        {
            errors.Add($"{path}:{nameof(options.CacheKeyPrefix)} is required.");
        }

        CheckKeys(errors);
        CheckEntry(errors, nameof(options.DefaultEntryOptions), options.DefaultEntryOptions);
        CheckEntry(errors, nameof(options.TagsDefaultEntryOptions), options.TagsDefaultEntryOptions);
        CheckNotNegative(errors, nameof(options.DistributedCacheCircuitBreakerDuration), options.DistributedCacheCircuitBreakerDuration);
        CheckNotNegative(errors, nameof(options.BackplaneCircuitBreakerDuration), options.BackplaneCircuitBreakerDuration);
        CheckNotNegative(errors, nameof(options.AutoRecoveryDelay), options.AutoRecoveryDelay);

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private void CheckKeys(List<string> errors)
    {
        // Relative paths leave out the section itself, whose key can be a cache name.
        foreach (var (entryPath, value) in section()?.AsEnumerable(makePathsRelative: true) ?? [])
        {
            var key = ConfigurationPath.GetSectionKey(entryPath);

            if (MissingLevel(key) is { } level)
            {
                errors.Add($"{path}:{entryPath} is not supported: the cache has no {level}.");
            }

            // FusionCache silently discards an out of range threshold, so the configured text is checked.
            if (key.Equals(nameof(FusionCacheEntryOptions.EagerRefreshThreshold), StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(value)
                && !(float.TryParse(value, CultureInfo.InvariantCulture, out var threshold) && threshold > 0 && threshold < 1))
            {
                errors.Add($"{path}:{entryPath} must be greater than 0 and lower than 1.");
            }
        }
    }

    // The level that a setting needs and the cache does not have, or null when the setting is accepted.
    private string? MissingLevel(string key)
    {
        var backplane = support.Any(item => item.Backplane);
        var distributed = support.Any(item => !item.Backplane);

        return Has("Backplane") ? Missing(backplane, "backplane")
            : Has("Distributed") || Has("Serializ") ? Missing(distributed, "distributed cache")
            : Has("AutoRecovery") ? Missing(backplane || distributed, "distributed cache or backplane")
            : null;

        bool Has(string word) => key.Contains(word, StringComparison.OrdinalIgnoreCase);

        static string? Missing(bool present, string level) => present ? null : level;
    }

    private void CheckNotNegative(List<string> errors, string name, TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            errors.Add($"{path}:{name} cannot be negative.");
        }
    }

    private void CheckEntry(List<string> errors, string name, FusionCacheEntryOptions entry)
    {
        var prefix = $"{path}:{name}:";

        Require(entry.Duration > TimeSpan.Zero, nameof(entry.Duration), "is required and must be positive");
        Require(entry.MemoryCacheDuration is null || entry.MemoryCacheDuration > TimeSpan.Zero, nameof(entry.MemoryCacheDuration), "must be positive");
        Require(entry.FailSafeMaxDuration >= TimeSpan.Zero, nameof(entry.FailSafeMaxDuration), "cannot be negative");
        Require(entry.FailSafeThrottleDuration >= TimeSpan.Zero, nameof(entry.FailSafeThrottleDuration), "cannot be negative");
        Require(entry.JitterMaxDuration >= TimeSpan.Zero, nameof(entry.JitterMaxDuration), "cannot be negative");
        Require(IsTimeout(entry.FactorySoftTimeout), nameof(entry.FactorySoftTimeout), "cannot be negative");
        Require(IsTimeout(entry.FactoryHardTimeout), nameof(entry.FactoryHardTimeout), "cannot be negative");
        Require(IsTimeout(entry.LockTimeout), nameof(entry.LockTimeout), "cannot be negative");
        Require(entry.MemoryLockTimeout is not { } lockTimeout || IsTimeout(lockTimeout), nameof(entry.MemoryLockTimeout), "cannot be negative");
        Require(entry.Size is null or >= 0, nameof(entry.Size), "cannot be negative");
        Require(entry.DistributedCacheDuration is null || entry.DistributedCacheDuration > TimeSpan.Zero, nameof(entry.DistributedCacheDuration), "must be positive");
        Require(entry.DistributedCacheFailSafeMaxDuration is null || entry.DistributedCacheFailSafeMaxDuration >= TimeSpan.Zero, nameof(entry.DistributedCacheFailSafeMaxDuration), "cannot be negative");
        Require(IsTimeout(entry.DistributedCacheSoftTimeout), nameof(entry.DistributedCacheSoftTimeout), "cannot be negative");
        Require(IsTimeout(entry.DistributedCacheHardTimeout), nameof(entry.DistributedCacheHardTimeout), "cannot be negative");

        void Require(bool valid, string property, string problem)
        {
            if (!valid)
            {
                errors.Add($"{prefix}{property} {problem}.");
            }
        }
    }

    private static bool IsTimeout(TimeSpan value) => value >= TimeSpan.Zero || value == Timeout.InfiniteTimeSpan;
}
