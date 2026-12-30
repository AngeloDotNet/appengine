namespace AppEngine.Results;

/// <summary>
/// Converts operation results to the action results of MVC controllers, with the same statuses and keys of <see cref="ApiResultExtensions"/>.
/// </summary>
/// <remarks>
/// The responses are written by MVC, so its JSON options, formatters and result filters apply.
/// </remarks>
public static class ActionResultExtensions
{
    extension(Result result)
    {
        /// <summary>
        /// Converts the operation result to an action result.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="successStatusCode">Status code to use on success; 204 when not specified.</param>
        /// <returns>A status code result on success; a problem details result on failure.</returns>
        public IActionResult ToActionResult(HttpContext httpContext, int? successStatusCode = null)
            => result.Success ? Empty(successStatusCode) : Failure(httpContext, result);

        /// <summary>
        /// Converts the operation result to an action result, which on success is a 201 response that points to the named route.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <returns>A created result on success; a problem details result on failure.</returns>
        public IActionResult ToActionResult(HttpContext httpContext, string? routeName, object? routeValues = null)
        {
            if (!result.Success)
            {
                return Failure(httpContext, result);
            }

            return routeName is null ? Empty(null) : new CreatedAtRouteResult(routeName, routeValues, null);
        }
    }

    extension<T>(Result<T> result)
    {
        /// <summary>
        /// Converts the operation result to an action result.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="successStatusCode">Status code to use on success; 200 with content, 204 without.</param>
        /// <returns>The content, or the file, on success; a problem details result on failure.</returns>
        public IActionResult ToActionResult(HttpContext httpContext, int? successStatusCode = null)
            => result.ToActionResult(httpContext, null, null, successStatusCode);

        /// <summary>
        /// Converts the operation result to an action result, which on success is a 201 response that points to the named route when one is given.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <param name="successStatusCode">Status code to use on success without a route; 200 with content, 204 without.</param>
        /// <returns>The content, or the file, on success; a problem details result on failure.</returns>
        public IActionResult ToActionResult(HttpContext httpContext, string? routeName, object? routeValues = null, int? successStatusCode = null)
        {
            if (!result.Success)
            {
                return Failure(httpContext, result);
            }

            // TryGetContent e non Content: per un tipo valore senza contenuto Content vale 0 o false
            object? body = result.TryGetContent(out var value) ? value : null;

            return body switch
            {
                ByteArrayFileContent file => new FileContentResult(file.Content, file.ContentType) { FileDownloadName = file.DownloadFileName },
                StreamFileContent file => new FileStreamResult(file.Content, file.ContentType) { FileDownloadName = file.DownloadFileName },
                var content when routeName is not null => new CreatedAtRouteResult(routeName, routeValues, content),
                null => Empty(successStatusCode),
                _ when successStatusCode == StatusCodes.Status204NoContent => new NoContentResult(),
                var content => new ObjectResult(content) { StatusCode = successStatusCode ?? StatusCodes.Status200OK }
            };
        }
    }

    private static StatusCodeResult Empty(int? statusCode) => new(statusCode ?? StatusCodes.Status204NoContent);

    private static IActionResult Failure(HttpContext httpContext, IGenericResult result)
    {
        // Stato, chiave e log sono quelli delle minimal API
        var source = ApiResultExtensions.Failure(httpContext, result).ProblemDetails;
        var factory = httpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        source.Extensions.TryGetValue("errors", out var errors);

        ProblemDetails problem;

        // Solo ValidationProblemDetails si scrive anche in XML con gli errori per campo
        if (errors is IDictionary<string, string[]> grouped)
        {
            var validation = factory.CreateValidationProblemDetails(httpContext, new ModelStateDictionary(), source.Status, source.Title,
                detail: source.Detail, instance: source.Instance);

            foreach (var (name, messages) in grouped)
            {
                validation.Errors[name] = messages;
            }

            problem = validation;
        }
        else
        {
            problem = factory.CreateProblemDetails(httpContext, source.Status, source.Title, detail: source.Detail, instance: source.Instance);

            if (errors is not null)
            {
                problem.Extensions["errors"] = errors;
            }
        }

        problem.Type ??= source.Type;

        // I formattatori XML di MVC non sanno scrivere l'elenco degli errori: JsonResult salta la negoziazione del formato
        return errors is null or IDictionary<string, string[]>
            ? new ObjectResult(problem) { StatusCode = source.Status }
            : new JsonResult(problem) { StatusCode = source.Status, ContentType = "application/problem+json" };
    }
}
