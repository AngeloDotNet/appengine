namespace AppEngine.Results;

/// <summary>
/// Converts operation results to HTTP responses whose failures carry translation keys and never exception messages.
/// </summary>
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
            => result.Success ? Empty(successStatusCode) : Failure(httpContext, result);

        /// <summary>
        /// Converts the operation result to an HTTP result, which on success is a 201 response that points to the named route.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <returns>A created result on success; a problem details result on failure.</returns>
        public IResult ToApiResponse(HttpContext httpContext, string? routeName, object? routeValues = null)
        {
            if (!result.Success)
            {
                return Failure(httpContext, result);
            }

            return routeName is null ? Empty(null) : TypedResults.CreatedAtRoute(routeName, routeValues);
        }
    }

    extension<T>(Result<T> result)
    {
        /// <summary>
        /// Converts the operation result to an HTTP result.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="successStatusCode">Status code to use on success; 200 with content, 204 without.</param>
        /// <returns>The content, or the file, on success; a problem details result on failure.</returns>
        public IResult ToApiResponse(HttpContext httpContext, int? successStatusCode = null)
            => result.ToApiResponse(httpContext, null, null, successStatusCode);

        /// <summary>
        /// Converts the operation result to an HTTP result, which on success is a 201 response that points to the named route when one is given.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <param name="successStatusCode">Status code to use on success without a route; 200 with content, 204 without.</param>
        /// <returns>The content, or the file, on success; a problem details result on failure.</returns>
        public IResult ToApiResponse(HttpContext httpContext, string? routeName, object? routeValues = null, int? successStatusCode = null)
        {
            if (!result.Success)
            {
                return Failure(httpContext, result);
            }

            // TryGetContent e non Content: per un tipo valore senza contenuto Content vale 0 o false
            object? body = result.TryGetContent(out var value) ? value : null;

            return body switch
            {
                ByteArrayFileContent file => TypedResults.File(file.Content, file.ContentType, file.DownloadFileName),
                StreamFileContent file => TypedResults.Stream(file.Content, file.ContentType, file.DownloadFileName),
                var content when routeName is not null => TypedResults.CreatedAtRoute(content, routeName, routeValues),
                null => Empty(successStatusCode),
                _ when successStatusCode == StatusCodes.Status204NoContent => TypedResults.NoContent(),
                var content => TypedResults.Json(content, statusCode: successStatusCode ?? StatusCodes.Status200OK)
            };
        }
    }

    private static StatusCodeHttpResult Empty(int? statusCode) => TypedResults.StatusCode(statusCode ?? StatusCodes.Status204NoContent);

    internal static ProblemHttpResult Failure(HttpContext httpContext, IGenericResult result)
    {
        if (result.Exception is { } exception && httpContext.RequestServices.GetService<ILoggerFactory>() is { } loggerFactory)
        {
            LogFailure(loggerFactory.CreateLogger(typeof(ApiResultExtensions).FullName!), exception);
        }

        var options = httpContext.RequestServices.GetService<IOptions<ApiResultOptions>>()?.Value ?? new ApiResultOptions();
        var extensions = new Dictionary<string, object?> { ["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier };

        if (result.ValidationErrors.Count > 0)
        {
            extensions["errors"] = options.ErrorResponseFormat == ErrorResponseFormat.List
                ? result.ValidationErrors
                : result.ValidationErrors.GroupBy(error => error.Name)
                    .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray());
        }

        // Dall'eccezione non si prende nulla: un fallimento con eccezione non ha né chiave né dettaglio
        return TypedResults.Problem(
            title: result.ErrorKey ?? ErrorKeys.For(result.FailureReason),
            detail: result.ErrorDetail,
            statusCode: options.StatusCodeFor(result.FailureReason),
            instance: httpContext.Request.Path,
            extensions: extensions);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The operation failed with an exception")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
