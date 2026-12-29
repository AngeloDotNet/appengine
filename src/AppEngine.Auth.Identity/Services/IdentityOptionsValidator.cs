namespace AppEngine.Auth.Identity.Services;

// Soglie minime: valgono sul risultato finale, da qualunque parte arrivi il valore (codice o configurazione)
internal sealed class IdentityOptionsValidator : IValidateOptions<IdentityOptions>
{
    private const int MinPasswordLength = 12;
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan MinLockout = TimeSpan.FromMinutes(5);

    public ValidateOptionsResult Validate(string? name, IdentityOptions options)
    {
        List<string> errors = [];

        if (options.Password.RequiredLength < MinPasswordLength)
        {
            errors.Add($"Password.RequiredLength must be at least {MinPasswordLength}.");
        }

        if (options.Lockout.MaxFailedAccessAttempts is < 1 or > MaxFailedAttempts)
        {
            errors.Add($"Lockout.MaxFailedAccessAttempts must be between 1 and {MaxFailedAttempts}.");
        }

        if (options.Lockout.DefaultLockoutTimeSpan < MinLockout)
        {
            errors.Add($"Lockout.DefaultLockoutTimeSpan must be at least {MinLockout}.");
        }

        if (!options.Lockout.AllowedForNewUsers)
        {
            errors.Add("Lockout.AllowedForNewUsers cannot be disabled.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
