namespace AppEngine.EFCore.ExceptionHandling;

internal sealed partial class ConcurrencyExceptionHandler(IProblemDetailsService problemDetailsService,
    ILogger<ConcurrencyExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException)
        {
            return false;
        }

        LogConflict();
        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        await problemDetailsService.TryWriteAsync(new()
        {
            HttpContext = httpContext,
            ProblemDetails = new() { Status = StatusCodes.Status409Conflict, Title = "ERROR_CONCURRENCY_CONFLICT" }
        });

        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The request was rejected because of a concurrency conflict")]
    private partial void LogConflict();
}
