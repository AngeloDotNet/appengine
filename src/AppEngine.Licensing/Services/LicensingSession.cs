using System.Data.Common;

namespace AppEngine.Licensing.Services;

// Un contesto proprio, per non salvare né annullare il lavoro in corso di chi chiama, sullo stesso database della richiesta
internal sealed class LicensingSession<TDbContext>(TDbContext context, IDisposable owner) : IAsyncDisposable, IDisposable
    where TDbContext : DbContext
{
    private static readonly string[] SqliteFileKeywords = ["Data Source", "DataSource", "Filename"];

    public TDbContext Context => context;

    public void Dispose() => owner.Dispose();

    public ValueTask DisposeAsync() => ((IAsyncDisposable)owner).DisposeAsync();

    public static LicensingSession<TDbContext> Open(IServiceProvider services, IServiceScopeFactory scopes)
    {
        var current = services.GetRequiredService<TDbContext>();

        if (CreateFromRequest(services, current.GetType()) is { } created)
        {
            // Sulla connessione condivisa della richiesta si finirebbe nella transazione di chi chiama
            if (IsSameDatabase(created, current) && !SharesConnection(created, current))
            {
                return new LicensingSession<TDbContext>(created, created);
            }

            // La registrazione dell'applicazione fa altro, per esempio è una factory: decide il container
            created.Dispose();
        }

        var session = FromNewScope(scopes);

        if (IsSameDatabase(session.Context, current))
        {
            return session;
        }

        session.Dispose();

        throw new InvalidOperationException(
            "Licensing cannot reach the database of the current request: choose the connection when the DbContext is configured.");
    }

    private static bool SharesConnection(DbContext context, DbContext current)
        => ReferenceEquals(context.Database.GetDbConnection(), current.Database.GetDbConnection());

    // Il modello cambia, per esempio, quando l'applicazione sceglie lo schema in base alla richiesta
    private static bool IsSameDatabase(DbContext context, DbContext current)
    {
        return DataSource(context) == DataSource(current)
            && DatabaseName(context) == DatabaseName(current)
            && ReferenceEquals(context.Model, current.Model);
    }

    // SQLite da aperto riporta il percorso completo e da chiuso quello scritto: vale sempre quello della stringa di connessione
    private static string DataSource(DbContext context)
    {
        var connection = context.Database.GetDbConnection();

        if (context.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite")
        {
            return connection.DataSource;
        }

        var parts = new DbConnectionStringBuilder { ConnectionString = connection.ConnectionString };

        // Un database in memoria privato è diverso per ogni connessione: vale ciò che riporta la connessione
        if (IsPrivateMemory(parts))
        {
            return connection.DataSource;
        }

        // Con più sinonimi SQLite usa l'ultimo: si confrontano tutti
        return string.Join('\n', SqliteFileKeywords.Select(keyword => parts.TryGetValue(keyword, out var value) ? value : null));
    }

    private static bool IsPrivateMemory(DbConnectionStringBuilder parts)
    {
        var inMemory = Has("Mode", "Memory") || SqliteFileKeywords.Any(keyword => Has(keyword, ":memory:"));

        return inMemory && !Has("Cache", "Shared");

        bool Has(string keyword, string expected)
            => parts.TryGetValue(keyword, out var value) && string.Equals(value as string, expected, StringComparison.OrdinalIgnoreCase);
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
                "Licensing needs the database name in the SQL Server connection string: add 'Initial Catalog' or 'Database'.");
        }

        // Il server può scriverlo con maiuscole diverse; un nome diverso vuol dire che il database è stato cambiato
        return string.Equals(configured, connection.Database, StringComparison.OrdinalIgnoreCase) ? configured : connection.Database;
    }

    private static TDbContext? CreateFromRequest(IServiceProvider services, Type type)
    {
        try
        {
            return (TDbContext)ActivatorUtilities.CreateInstance(services, type);
        }
        catch (InvalidOperationException)
        {
            // Un contesto che il container costruisce a modo suo non si può creare così: si usa uno scope nuovo
            return null;
        }
    }

    private static LicensingSession<TDbContext> FromNewScope(IServiceScopeFactory scopes)
    {
        var scope = scopes.CreateAsyncScope();

        return new LicensingSession<TDbContext>(scope.ServiceProvider.GetRequiredService<TDbContext>(), scope);
    }
}
