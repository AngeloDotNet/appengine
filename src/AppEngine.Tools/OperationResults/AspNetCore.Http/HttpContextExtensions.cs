using Microsoft.AspNetCore.Http;

namespace AppEngine.Tools.OperationResults.AspNetCore.Http;

/// <summary>
/// Provides extension methods to create an HTTP response from an operation result.
/// </summary>
public static class HttpContextExtensions
{
    extension(HttpContext httpContext)
    {
        /// <summary>
        /// Creates the HTTP response for the operation result.
        /// </summary>
        /// <param name="result">The operation result.</param>
        /// <param name="successStatusCode">Status code to use on success; 204 when not specified.</param>
        /// <returns>The HTTP result.</returns>
        public IResult CreateResponse(Result result, int? successStatusCode = null)
            => result.ToResponse(httpContext, successStatusCode);

        /// <summary>
        /// Creates the HTTP response for the operation result, which on success is a 201 response that points to the named route.
        /// </summary>
        /// <param name="result">The operation result.</param>
        /// <param name="routeName">The name of the route of the created resource.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <returns>The HTTP result.</returns>
        public IResult CreateResponse(Result result, string? routeName, object? routeValues = null)
            => result.ToResponse(httpContext, routeName, routeValues);

        /// <summary>
        /// Creates the HTTP response for the operation result, which on success carries its content.
        /// </summary>
        /// <param name="result">The operation result.</param>
        /// <param name="successStatusCode">Status code to use on success; 200 when not specified, while a success without content returns 204.</param>
        /// <returns>The HTTP result.</returns>
        public IResult CreateResponse<T>(Result<T> result, int? successStatusCode = null)
            => result.ToResponse(httpContext, null, null, successStatusCode);

        /// <summary>
        /// Creates the HTTP response for the operation result, which on success carries its content or points to the named route.
        /// </summary>
        /// <param name="result">The operation result.</param>
        /// <param name="routeName">The name of the route of the created resource; when not specified the content is returned.</param>
        /// <param name="routeValues">The route values of the created resource.</param>
        /// <param name="successStatusCode">Status code to use on success; 200 when not specified, while a success without content returns 204.</param>
        /// <returns>The HTTP result.</returns>
        public IResult CreateResponse<T>(Result<T> result, string? routeName, object? routeValues = null, int? successStatusCode = null)
            => result.ToResponse(httpContext, routeName, routeValues, successStatusCode);
    }
}