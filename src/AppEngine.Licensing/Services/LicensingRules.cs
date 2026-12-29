namespace AppEngine.Licensing.Services;

// Valori ammessi, comuni a lettura, consumo e amministrazione
internal static class LicensingRules
{
    // Solo caratteri ASCII: un codice finisce nel sorgente e negli indirizzi
    public static bool IsValidCode(string? code)
        => code is { Length: > 0 and <= LicensingModelBuilderExtensions.CodeLength }
            && code.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':')
            && code.Any(char.IsAsciiLetterOrDigit);

    public static bool IsValidSubject(string? value) => IsValidText(value, LicensingModelBuilderExtensions.SubjectLength);

    public static bool IsValidTenant(string? value) => IsValidText(value, LicensingModelBuilderExtensions.TenantLength);

    private static bool IsValidText(string? value, int maxLength)
        => !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && !value.Any(char.IsControl);
}
