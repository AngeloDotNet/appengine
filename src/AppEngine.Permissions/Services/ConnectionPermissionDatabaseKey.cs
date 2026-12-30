namespace AppEngine.Permissions.Services;

internal sealed class ConnectionPermissionDatabaseKey : IPermissionDatabaseKey
{
    // Server e database della connessione: non contengono la password
    public string GetKey(DbContext context)
    {
        var connection = context.Database.GetDbConnection();

        return $"{connection.DataSource}\n{connection.Database}";
    }
}
