namespace AppEngine.Permissions.Services;

// Come l'applicazione ha registrato il contesto; letto al primo uso, così vale anche una registrazione successiva
internal sealed class PermissionContextRegistration<TDbContext>(IServiceCollection services)
    where TDbContext : DbContext
{
    private readonly Lazy<bool> buildsByType = new(() =>
        services.LastOrDefault(service => !service.IsKeyedService && service.ServiceType == typeof(TDbContext))?.ImplementationType is not null);

    // Vero con AddDbContext: il container si limita a chiamare il costruttore
    public bool BuildsByType => buildsByType.Value;
}
