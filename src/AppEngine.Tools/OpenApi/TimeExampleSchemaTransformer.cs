using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppEngine.Tools.OpenApi;

/// <summary>
/// OpenAPI schema transformer that adds example values for <see cref="TimeSpan"/> and <see cref="TimeOnly"/> schemas.
/// </summary>
public class TimeExampleSchemaTransformer : IOpenApiSchemaTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        if (type == typeof(TimeSpan) || type == typeof(TimeSpan?) || type == typeof(TimeOnly) || type == typeof(TimeOnly?))
        {
            schema.Example = JsonValue.Create(DateTime.Now.ToString("HH:mm:ss"));
        }

        return Task.CompletedTask;
    }
}