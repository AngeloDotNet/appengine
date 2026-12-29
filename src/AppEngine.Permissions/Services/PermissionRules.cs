namespace AppEngine.Permissions.Services;

// Regole comuni al calcolo e all'amministrazione: valori ammessi e chiavi della cache
internal static class PermissionRules
{
    public const int DescriptionLength = 512;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static bool IsValidSubject(string? value) => IsValidText(value, PermissionModelBuilderExtensions.SubjectLength);

    public static bool IsValidTenant(string? value) => IsValidText(value, PermissionModelBuilderExtensions.TenantLength);

    // Solo caratteri ASCII: un codice finisce nel sorgente e negli indirizzi; "." e ".." da soli verrebbero tolti dal percorso
    public static bool IsValidCode(string? code)
        => code is { Length: > 0 and <= PermissionModelBuilderExtensions.CodeLength }
            && code.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':')
            && code.Any(char.IsAsciiLetterOrDigit);

    public static string RoleKey(string roleName) => $"role:{roleName}";

    public static string UserKey(string userId) => $"user:{userId}";

    public static string PermissionTag(string code) => $"permission:{code}";

    private static bool IsValidText(string? value, int maxLength)
        => !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && !value.Any(char.IsControl);
}
