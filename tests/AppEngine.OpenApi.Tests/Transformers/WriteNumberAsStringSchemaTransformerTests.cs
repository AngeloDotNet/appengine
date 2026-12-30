using System.Text.Json.Serialization;
using AppEngine.OpenApi.Extensions;

namespace AppEngine.OpenApi.Tests.Transformers;

/// <summary>
/// Test dello schema delle proprietà numeriche scritte come stringa.
/// </summary>
public sealed class WriteNumberAsStringSchemaTransformerTests
{
    public sealed class Amounts
    {
        [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
        public int Required { get; set; }

        [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
        public int? Optional { get; set; }
    }

    [Fact]
    public async Task Schema_NullableNumber_StaysNullable()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi("v1", options => options.WriteNumberAsString());

        await using var app = builder.Build();
        app.MapGet("/amounts", () => new Amounts()).Produces<Amounts>();
        app.MapOpenApi("/openapi/{documentName}.json");

        await app.StartAsync();
        using var client = app.GetTestClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));

        var properties = document.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("Amounts").GetProperty("properties");

        Assert.Equal(["string"], TypesOf(properties.GetProperty("required")));
        Assert.Equal(["null", "string"], TypesOf(properties.GetProperty("optional")));
    }

    private static string[] TypesOf(JsonElement schema)
    {
        var type = schema.GetProperty("type");

        return type.ValueKind == JsonValueKind.Array
            ? [.. type.EnumerateArray().Select(value => value.GetString()!).Order()]
            : [type.GetString()!];
    }
}
