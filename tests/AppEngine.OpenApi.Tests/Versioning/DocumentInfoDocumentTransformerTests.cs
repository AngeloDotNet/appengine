using System.Text.Json;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using AppEngine.OpenApi.Settings;
using AppEngine.OpenApi.Versioning.Transformers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.OpenApi.Tests.Versioning;

/// <summary>
/// Test delle informazioni del documento OpenAPI prodotte da <see cref="DocumentInfoDocumentTransformer"/>.
/// </summary>
public sealed class DocumentInfoDocumentTransformerTests
{
    [Fact]
    public async Task Document_WithDefaultSettings_ContainsNoSampleText()
    {
        var root = await GetDocumentAsync(configure: null);
        var info = root.GetProperty("info");

        Assert.Equal("API", info.GetProperty("title").GetString());
        Assert.False(info.TryGetProperty("description", out _));
        Assert.False(info.TryGetProperty("license", out _));
        Assert.False(root.TryGetProperty("externalDocs", out _));
    }

    [Fact]
    public async Task Document_WithConfiguredSettings_ShowsConfiguredValues()
    {
        var root = await GetDocumentAsync(settings =>
        {
            settings.TitleInfoApiVersion = "Orders API";
            settings.TextInfoApiVersion = "Order management.";
            settings.ExternalDocsText = "Docs";
            settings.ExternalDocsUri = new Uri("https://docs.example.com");
            settings.LicenseText = "Apache-2.0";
            settings.LicenseUri = new Uri("https://www.apache.org/licenses/LICENSE-2.0");
        });

        var info = root.GetProperty("info");

        Assert.Equal("Orders API", info.GetProperty("title").GetString());
        Assert.Equal("Order management.", info.GetProperty("description").GetString());
        Assert.Equal("Apache-2.0", info.GetProperty("license").GetProperty("name").GetString());
        Assert.Equal("https://docs.example.com", root.GetProperty("externalDocs").GetProperty("url").GetString());
    }

    private static async Task<JsonElement> GetDocumentAsync(Action<ApiDocsSettings>? configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        // Un solo documento "v1", descritto da un provider fisso: il transformer legge solo le descrizioni delle versioni.
        builder.Services.AddSingleton<IApiVersionDescriptionProvider>(
            new FixedApiVersionDescriptionProvider(new ApiVersionDescription(new ApiVersion(1, 0), "v1", false, null!, null!)));
        builder.Services.AddOpenApi("v1", options => options.AddDocumentTransformer<DocumentInfoDocumentTransformer>());

        await using var app = builder.Build();
        app.MapGet("/ping", () => Results.Ok());
        app.MapOpenApi("/openapi/{documentName}.json");

        await app.StartAsync();
        using var client = app.GetTestClient();
        var json = await client.GetStringAsync("/openapi/v1.json");
        await app.StopAsync();

        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class FixedApiVersionDescriptionProvider(ApiVersionDescription description) : IApiVersionDescriptionProvider
    {
        public IReadOnlyList<ApiVersionDescription> ApiVersionDescriptions { get; } = [description];
    }
}
