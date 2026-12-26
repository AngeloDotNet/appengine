using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AppEngine.Errors;

internal sealed partial class DefaultExceptionHandler(IProblemDetailsService problemDetailsService, IHostEnvironment hostEnvironment,
    ILogger<DefaultExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Il client ha chiuso la richiesta: non è un errore del server
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogRequestCanceled();
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;

            return true;
        }

        var statusCode = exception is BadHttpRequestException badHttpRequestException
            ? badHttpRequestException.StatusCode
            : StatusCodes.Status500InternalServerError;

        httpContext.Response.StatusCode = statusCode;

        // Da .NET 10 il middleware non registra le eccezioni gestite: il log va scritto qui
        var method = Sanitize(httpContext.Request.Method);
        var path = Sanitize(httpContext.Request.Path);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandledException(exception, method, path);
        }
        else
        {
            LogRequestRejected(method, path, statusCode);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = ReasonPhrases.GetReasonPhrase(statusCode),
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}"
        };

        var activity = httpContext.Features.Get<IHttpActivityFeature>()?.Activity;
        problemDetails.Extensions["traceId"] = activity?.Id ?? httpContext.TraceIdentifier;
        problemDetails.Extensions["requestId"] = httpContext.TraceIdentifier;

        if (hostEnvironment.IsDevelopment())
        {
            AddExceptionDetails(problemDetails, exception);
        }

        await problemDetailsService.TryWriteAsync(new()
        {
            HttpContext = httpContext,
            AdditionalMetadata = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint?.Metadata,
            ProblemDetails = problemDetails,
            Exception = exception
        });

        return true;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The request was canceled by the client")]
    private partial void LogRequestCanceled();

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private partial void LogUnhandledException(Exception exception, string method, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {Method} {Path} rejected with status {StatusCode}")]
    private partial void LogRequestRejected(string method, string path, int statusCode);

    private static void AddExceptionDetails(ProblemDetails problemDetails, Exception exception)
    {
        problemDetails.Title = exception.GetType().FullName;
        problemDetails.Detail = exception.Message;
        problemDetails.Extensions["stackTrace"] = exception.StackTrace;

        if (exception.InnerException is not null)
        {
            problemDetails.Extensions["innerException"] = new
            {
                Title = exception.InnerException.GetType().FullName,
                Detail = exception.InnerException.Message
            };
        }
    }

    private static string Sanitize(string value)
        => value.Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal);
}
