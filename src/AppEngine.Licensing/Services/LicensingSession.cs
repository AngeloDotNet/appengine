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
        var session = CreateFromRequest(services, current.GetType()) is { } created
            ? new LicensingSession<TDbContext>(created, created)
            : FromNewScope(scopes);
        var connection = session.Context.Database.GetDbConnection();

        if (connection.DataSource == current.Database.GetDbConnection().DataSource
            && connection.Database == current.Database.GetDbConnection().Database)
        {
            return session;
        }

        session.Dispose();

        throw new InvalidOperationException(
            "Licensing cannot reach the database of the current request: choose the connection when the DbContext is configured.");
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
