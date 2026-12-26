using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OperationResults;
using OperationResults.AspNetCore.Http;

namespace AppEngine.Results;

/// <summary>
/// Converts operation results to HTTP responses whose failures carry translation keys and never exception messages.
/// </summary>
/// <remarks>
/// Use these methods instead of <c>ToResponse</c> and <c>CreateResponse</c> of the underlying package, which copy
/// the exception messages into the response.
/// </remarks>
public static partial class ApiResultExtensions
{
    extension(Result result)
    {
        /// <summary>
        /// Converts the operation result to an HTTP result.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="successStatusCode">Status code to use on success; 204 when not specified.</param>
        /// <returns>A status code result on success; a problem details result on failure.</returns>
        public IResult ToApiResponse(HttpContext httpContext, int? successStatusCode = null)
            => result.Success
                ? result.ToResponse(httpContext, successStatusCode)
                : Failure(httpContext, result.FailureReason, result.Error, result.ErrorMessage, result.ErrorDetail, result.ValidationErrors);

        /// <summary>
        /// Converts the operation result to an HTTP result, which on success is a 201 response that points to the named route.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <returns>A created result on success; a problem details result on failure.</returns>
        public IResult ToApiResponse(HttpContext httpContext, string? routeName, object? routeValues = null)
            => result.Success
                ? result.ToResponse(httpContext, routeName, routeValues)
                : Failure(httpContext, result.FailureReason, result.Error, result.ErrorMessage, result.ErrorDetail, result.ValidationErrors);
    }

    extension<T>(Result<T> result)
    {
        /// <summary>
        /// Converts the operation result to an HTTP result.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="successStatusCode">Status code to use on success; 200 with content, 204 without.</param>
        /// <returns>The content on success; a problem details result, or the content of the failure, otherwise.</returns>
        public IResult ToApiResponse(HttpContext httpContext, int? successStatusCode = null)
            => result.ToApiResponse(httpContext, null, null, successStatusCode);

        /// <summary>
        /// Converts the operation result to an HTTP result, which on success is a 201 response that points to the named route when one is given.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <param name="successStatusCode">Status code to use on success; 200 with content, 204 without.</param>
        /// <returns>The content on success; a problem details result, or the content of the failure, otherwise.</returns>
        public IResult ToApiResponse(HttpContext httpContext, string? routeName, object? routeValues = null, int? successStatusCode = null)
        {
            if (result.Success)
            {
                return result.ToResponse(httpContext, routeName, routeValues, successStatusCode);
            }

            // Con i tipi valore il contenuto assente vale default: senza questo controllo uscirebbe al posto del ProblemDetails
            if (EqualityComparer<T>.Default.Equals(result.Content!, default!))
            {
                return Failure(httpContext, result.FailureReason, result.Error, result.ErrorMessage, result.ErrorDetail, result.ValidationErrors);
            }

            LogError(httpContext, result.Error);

            return Result<T>.Fail(ReasonFor(result.FailureReason, result.ValidationErrors), result.Content!, result.ValidationErrors).ToResponse(httpContext);
        }
    }

    private static IResult Failure(HttpContext httpContext, int failureReason, Exception? error, string? message, string? detail,
        IEnumerable<ValidationError>? validationErrors)
    {
        LogError(httpContext, error);

        // Se c'è un'eccezione, messaggio e dettaglio vengono da lei e non escono
        var title = error is null ? message : null;
        title ??= validationErrors?.Any() == true ? ErrorKeys.Validation : ErrorKeys.For(failureReason);

        return Result.Fail(ReasonFor(failureReason, validationErrors), title, error is null ? detail : null, validationErrors).ToResponse(httpContext);
    }

    // Gli errori di validazione rispondono 422; il 400 resta alla richiesta malformata, che non ha errori per campo
    private static int ReasonFor(int failureReason, IEnumerable<ValidationError>? validationErrors)
        => failureReason == FailureReasons.ClientError && validationErrors?.Any() == true
            ? FailureReasons.InvalidContent
            : failureReason;

    private static void LogError(HttpContext httpContext, Exception? error)
    {
        if (error is not null && httpContext.RequestServices.GetService<ILoggerFactory>() is { } loggerFactory)
        {
            LogFailure(loggerFactory.CreateLogger(typeof(ApiResultExtensions).FullName!), error);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The operation failed with an exception")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
