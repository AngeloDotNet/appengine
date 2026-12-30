namespace AppEngine.Permissions.Services;

internal static class PermissionCacheScope
{
    // Prefisso di chiavi e tag di un database: l'impronta ha lunghezza fissa e non contiene separatori
    public static string Prefix(IPermissionDatabaseKey databaseKey, DbContext context)
    {
        var key = databaseKey.GetKey(context);
        ArgumentException.ThrowIfNullOrEmpty(key);

        return $"{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))}:";
    }
}
