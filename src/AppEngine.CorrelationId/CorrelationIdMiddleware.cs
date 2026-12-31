namespace AppEngine.CorrelationId;

internal sealed class CorrelationIdMiddleware(RequestDelegate next, IOptions<CorrelationIdSettings> settings, ILogger<CorrelationIdMiddleware> logger)
{
    // Chiave di HttpContext.Items: un oggetto, così nessun altro componente la può sovrascrivere per omonimia
    internal static readonly object ItemKey = new();

    private const int MaxLength = 128;

    private static readonly Func<ILogger, string, IDisposable?> CorrelationScope = LoggerMessage.DefineScope<string>("CorrelationId: {CorrelationId}");

    // Solo caratteri che non permettono di iniettare header o righe di log
    private static readonly SearchValues<char> AllowedChars =
        SearchValues.Create("-_.0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    public async Task InvokeAsync(HttpContext context)
    {
        var header = settings.Value.HeaderName;
        var sent = context.Request.Headers[header];
        var correlationId = sent.Count == 1 && IsValid(sent[0]) ? sent[0]! : Guid.CreateVersion7().ToString("N");

        // Anche il resto dell'applicazione legge solo il valore controllato, mai quello scartato
        context.Request.Headers[header] = correlationId;
        context.Items[ItemKey] = correlationId;

        // All'avvio della risposta: un gestore delle eccezioni che azzera gli header non lo cancella
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[header] = correlationId;
            return Task.CompletedTask;
        });

        using (CorrelationScope(logger, correlationId))
        {
            await next(context);
        }
    }

    private static bool IsValid(string? value)
        => value is { Length: > 0 and <= MaxLength } && !value.AsSpan().ContainsAnyExcept(AllowedChars);
}
