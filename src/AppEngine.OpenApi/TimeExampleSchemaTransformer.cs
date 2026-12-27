using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppEngine.OpenApi;

/// <summary>
/// OpenAPI schema transformer that adds example values for <see cref="TimeSpan"/> and <see cref="TimeOnly"/> schemas.
/// </summary>
/// <remarks>The example time is read from the injected <see cref="TimeProvider"/>, so the generated document can be tested with a fixed clock.</remarks>
/// <param name="timeProvider">The clock used to build the example value.</param>
public class TimeExampleSchemaTransformer(TimeProvider timeProvider) : IOpenApiSchemaTransformer
{
    private readonly TimeProvider timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        if (type == typeof(TimeSpan) || type == typeof(TimeSpan?) || type == typeof(TimeOnly) || type == typeof(TimeOnly?))
        {
            var exampleTime = timeProvider.GetLocalNow().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            schema.Examples = [JsonValue.Create(exampleTime)];
        }

        return Task.CompletedTask;
    }
}
