namespace AppEngine.Licensing.Services;

// Un contesto proprio, per non salvare né annullare il lavoro in corso di chi chiama, sullo stesso database della richiesta
internal sealed class LicensingSession<TDbContext>(TDbContext context, IDisposable owner) : IAsyncDisposable, IDisposable
    where TDbContext : DbContext
{
    public TDbContext Context => context;

    public void Dispose() => owner.Dispose();

    public ValueTask DisposeAsync() => ((IAsyncDisposable)owner).DisposeAsync();

    public static LicensingSession<TDbContext> Open(IServiceProvider services, IServiceScopeFactory scopes)
    {
        var current = services.GetRequiredService<TDbContext>();

        if (CreateFromRequest(services, current.GetType()) is { } created)
        {
            if (IsSameDatabase(created, current))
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

    // Il modello cambia, per esempio, quando l'applicazione sceglie lo schema in base alla richiesta
    private static bool IsSameDatabase(DbContext context, DbContext current)
    {
        var connection = context.Database.GetDbConnection();
        var expected = current.Database.GetDbConnection();

        return connection.DataSource == expected.DataSource && connection.Database == expected.Database
            && ReferenceEquals(context.Model, current.Model);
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
