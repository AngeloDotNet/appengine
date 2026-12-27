using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.OpenApi;

namespace AppEngine.Routing;

/// <summary>
/// Provides extension methods that enrich the OpenAPI metadata of route handlers.
/// </summary>
public static class RouteHandlerBuilderExtensions
{
    /// <summary>
    /// Declares that the endpoint can return a problem details response for each of the given status codes.
    /// </summary>
    /// <param name="builder">The route handler builder.</param>
    /// <param name="statusCodes">The HTTP status codes to declare.</param>
    /// <returns>The same builder, to allow chaining.</returns>
    public static RouteHandlerBuilder ProducesDefaultProblem(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
        {
            builder.ProducesProblem(statusCode);
        }

        return builder;
    }

    extension(RouteHandlerBuilder builder)
    {
        /// <summary>
        /// Sets the OpenAPI description of the response with the given status code.
        /// </summary>
        /// <param name="statusCode">The HTTP status code of the response.</param>
        /// <param name="description">The description to set.</param>
        /// <returns>The same builder, to allow chaining.</returns>
        public RouteHandlerBuilder WithResponseDescription(int statusCode, string description)
        {
            builder.AddOpenApiOperationTransformer((operation, _, _) =>
            {
                if (operation.Responses?.TryGetValue(statusCode.ToString(CultureInfo.InvariantCulture), out var response) == true)
                {
                    response.Description = description;
                }

                return Task.CompletedTask;
            });

            return builder;
        }

        /// <summary>
        /// Documents the <c>Location</c> response header in the OpenAPI description.
        /// </summary>
        /// <param name="description">Description of the header.</param>
        /// <param name="statusCode">The HTTP status code of the response that carries the header.</param>
        /// <returns>The same builder, to allow chaining.</returns>
        public RouteHandlerBuilder WithLocationHeader(string description = "Location of the created resource", int statusCode = StatusCodes.Status201Created)
        {
            builder.AddOpenApiOperationTransformer((operation, _, _) =>
            {
                if (operation.Responses?.TryGetValue(statusCode.ToString(CultureInfo.InvariantCulture), out var response) == true)
                {
                    if (response is OpenApiResponse openApiResponse && openApiResponse.Headers == null)
                    {
                        openApiResponse.Headers = new Dictionary<string, IOpenApiHeader>();
                    }

                    response.Headers?["Location"] = new OpenApiHeader
                    {
                        Description = description,
                        Required = true,
                        Schema = new OpenApiSchema
                        {
                            Type = JsonSchemaType.String,
                            Format = "uri"
                        }
                    };
                }

                return Task.CompletedTask;
            });

            return builder;
        }
    }
}