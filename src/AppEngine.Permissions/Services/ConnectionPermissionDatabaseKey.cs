using System.Data.Common;

namespace AppEngine.Permissions.Services;

internal sealed class ConnectionPermissionDatabaseKey : IPermissionDatabaseKey
{
    private static readonly string[] SqliteFileKeywords = ["Data Source", "DataSource", "Filename"];

    // Server e database della connessione: non contengono la password
    public string GetKey(DbContext context) => $"{DataSource(context)}\n{DatabaseName(context)}";

    // SQLite da aperto riporta il percorso completo e da chiuso quello scritto: vale sempre quello della stringa di connessione
    private static string DataSource(DbContext context)
    {
        var connection = context.Database.GetDbConnection();

        if (context.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite")
        {
            return connection.DataSource;
        }

        var parts = new DbConnectionStringBuilder { ConnectionString = connection.ConnectionString };

        // Con più sinonimi nella stessa stringa SQLite usa l'ultimo: entrano tutti, così due file non hanno la stessa chiave
        return string.Join('\n', SqliteFileKeywords.Select(keyword => parts.TryGetValue(keyword, out var value) ? value : null));
    }

    // Con SQL Server il nome va nella stringa di connessione: senza, a connessione chiusa risulta vuoto e da aperta no
    private static string DatabaseName(DbContext context)
    {
        var connection = context.Database.GetDbConnection();

        if (context.Database.ProviderName != "Microsoft.EntityFrameworkCore.SqlServer")
        {
            return connection.Database;
        }

        var parts = new DbConnectionStringBuilder { ConnectionString = connection.ConnectionString };

        if ((!parts.TryGetValue("Initial Catalog", out var value) && !parts.TryGetValue("Database", out value))
            || value is not string { Length: > 0 } configured)
        {
            throw new InvalidOperationException(
                "Permissions needs the database name in the SQL Server connection string: add 'Initial Catalog' or 'Database'.");
        }

        // Il server può scriverlo con maiuscole diverse; un nome diverso vuol dire che il database è stato cambiato
        return string.Equals(configured, connection.Database, StringComparison.OrdinalIgnoreCase) ? configured : connection.Database;
    }
}
