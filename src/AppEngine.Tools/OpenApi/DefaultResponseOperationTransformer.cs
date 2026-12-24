using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppEngine.Tools.OpenApi;

/// <summary>
/// OpenAPI operation transformer that adds a default error response, described by the problem details schema.
/// </summary>
public class DefaultResponseOperationTransformer : IOpenApiOperationTransformer
{
    /// <summary>
    /// Gets or sets the key of the default response.
    /// </summary>
    public string DefaultResponseCode { get; set; } = "default";
    /// <summary>
    /// Gets or sets the description of the default response.
    /// </summary>
    public string DefaultDescription { get; set; } = "Error";

    /// <inheritdoc />
    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        // Ensure ProblemDetails schema is generated.
        var problemDetailsSchema = await context.GetOrCreateSchemaAsync(typeof(ProblemDetails), cancellationToken: cancellationToken);
        context.Document?.AddComponent(nameof(ProblemDetails), problemDetailsSchema);

        // Reference the schema in responses.
        operation.Responses ??= [];
        operation.Responses.TryAdd(DefaultResponseCode, new OpenApiResponse
        {
            Description = DefaultDescription,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [MediaTypeNames.Application.ProblemJson] = new()
                {
                    Schema = new OpenApiSchemaReference(nameof(ProblemDetails), context.Document)
                }
            }
        });
    }
}