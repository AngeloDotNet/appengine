namespace AppEngine.Idempotency;

// Un endpoint marcato senza il middleware eseguirebbe i doppioni, e l'attributo su un handler minimal API non
// controlla la posizione del middleware: si verifica a pipeline costruita, quando gli endpoint sono noti
internal sealed class IdempotencyStartupCheck(IServiceProvider services) : IHostedLifecycleService
{
    public bool MiddlewareAdded { get; set; }

    public Task StartedAsync(CancellationToken cancellationToken)
    {
        var marked = services.GetService<EndpointDataSource>()?.Endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<EngineIdempotencyAttribute>() is not null)
            .ToList() ?? [];

        if (!MiddlewareAdded && marked.Count > 0)
        {
            throw new InvalidOperationException(
                $"Call {nameof(IdempotencyExtensions.UseEngineIdempotency)}: the endpoint '{marked[0].DisplayName}' asks for idempotency.");
        }

        // Controller e pagine hanno un ActionDescriptor: lì il filtro dell'attributo viene eseguito
        var unguarded = marked.Find(endpoint => endpoint.Metadata.GetMetadata<ActionDescriptor>() is null
            && endpoint.Metadata.GetMetadata<IdempotencyConventionMarker>() is null);

        return unguarded is null
            ? Task.CompletedTask
            : throw new InvalidOperationException(
                $"Use {nameof(IdempotencyExtensions.WithEngineIdempotency)} on the endpoint '{unguarded.DisplayName}': "
                + "the [EngineIdempotency] attribute alone only works on controllers and pages.");
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
