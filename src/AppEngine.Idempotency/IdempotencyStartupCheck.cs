namespace AppEngine.Idempotency;

// Un endpoint marcato senza il middleware eseguirebbe i doppioni. L'attributo su un handler minimal API non ha altri
// controlli, quindi si verifica a pipeline costruita, quando gli endpoint sono noti
internal sealed class IdempotencyStartupCheck(IServiceProvider services) : IHostedLifecycleService
{
    public bool MiddlewareAdded { get; set; }

    public Task StartedAsync(CancellationToken cancellationToken)
    {
        var marked = MiddlewareAdded
            ? null
            : services.GetService<EndpointDataSource>()?.Endpoints
                .FirstOrDefault(endpoint => endpoint.Metadata.GetMetadata<EngineIdempotencyAttribute>() is not null);

        return marked is null
            ? Task.CompletedTask
            : throw new InvalidOperationException(
                $"Call {nameof(IdempotencyExtensions.UseEngineIdempotency)}: the endpoint '{marked.DisplayName}' asks for idempotency.");
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
