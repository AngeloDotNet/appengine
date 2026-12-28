namespace AppEngine.OpenApi.Versioning.Transformers;

/// <summary>
/// OpenAPI operation transformer that marks the operations of a deprecated API version.
/// </summary>
public sealed class ApiVersionDeprecatedTransformer : IOpenApiOperationTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        operation.Deprecated |= context.Description.IsDeprecated;
        return Task.CompletedTask;
    }
}