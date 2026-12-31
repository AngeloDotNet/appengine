namespace AppEngine.HealthChecks.Validators;

internal sealed class HealthCheckSettingsValidator : IValidateOptions<HealthCheckSettings>
{
    public ValidateOptionsResult Validate(string? name, HealthCheckSettings options)
    {
        var failures = new List<string>();

        CheckPath(options.LivePath, nameof(options.LivePath), failures);
        CheckPath(options.ReadyPath, nameof(options.ReadyPath), failures);

        if (string.Equals(options.LivePath?.TrimEnd('/'), options.ReadyPath?.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        {
            failures.Add($"{HealthCheckSettings.SectionName}: LivePath and ReadyPath must be different.");
        }

        if (options.DatabaseTimeoutSeconds <= 0)
        {
            failures.Add($"{HealthCheckSettings.SectionName}:{nameof(options.DatabaseTimeoutSeconds)} must be greater than zero.");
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
