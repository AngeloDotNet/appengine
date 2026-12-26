using System.Text.Json;
using Asp.Versioning;
using Asp.Versioning.Builder;
using AppEngine.Tools.DependencyInjection;
using AppEngine.Tools.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppEngine.Tools.Tests.Versioning;

/// <summary>
/// Test dell'associazione di <see cref="ApiDocsSettings"/> alla sezione <c>ApiDocs</c> della configurazione.
/// </summary>
public sealed class ApiDocsSettingsBindingTests
{
    [Fact]
    public void AddVersioningApi_BindsApiDocsSection_ToApiDocsSettings()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ApiDocs:TitleInfoApiVersion"] = "Orders API",
            ["ApiDocs:TextInfoApiVersion"] = "Order management.",
        });

        builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), [], new KeyCloakSettings());

        using var provider = builder.Services.BuildServiceProvider();
        var settings = provider.GetRequiredService<IOptions<ApiDocsSettings>>().Value;

        Assert.Equal("Orders API", settings.TitleInfoApiVersion);
        Assert.Equal("Order management.", settings.TextInfoApiVersion);
    }

    [Fact]
    public async Task AddVersioningApi_ConfiguredTitle_IsPublishedInOpenApiDocument()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ApiDocs:TitleInfoApiVersion"] = "Orders API",
        });

        builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), [], new KeyCloakSettings());

        await using var app = builder.Build();

        // Un endpoint versionato fa comparire la versione "v1" nelle descrizioni dell'API.
        var versionSet = app.NewApiVersionSet().HasApiVersion(new ApiVersion(1, 0)).Build();
        app.MapGet("/ping", () => Results.Ok()).WithApiVersionSet(versionSet).MapToApiVersion(new ApiVersion(1, 0));
        app.MapOpenApi("/openapi/{documentName}.json");

        await app.StartAsync();
        using var client = app.GetTestClient();
        var json = await client.GetStringAsync("/openapi/v1.json");
        await app.StopAsync();

        using var document = JsonDocument.Parse(json);
        var title = document.RootElement.GetProperty("info").GetProperty("title").GetString();

        Assert.Equal("Orders API", title);
    }
}
