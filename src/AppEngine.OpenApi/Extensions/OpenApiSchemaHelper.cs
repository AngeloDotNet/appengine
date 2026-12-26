using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace AppEngine.OpenApi.Extensions;

/// <summary>
/// Provides helpers to build OpenAPI schemas.
/// </summary>
public static class OpenApiSchemaHelper
{
    /// <summary>
    /// Creates a string schema.
    /// </summary>
    /// <param name="defaultValue">Optional default value of the schema.</param>
    /// <returns>The new schema.</returns>
    public static OpenApiSchema CreateStringSchema(string? defaultValue = null)
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Default = defaultValue is not null ? JsonValue.Create(defaultValue.ToString()) : null
        };

        return schema;
    }
}