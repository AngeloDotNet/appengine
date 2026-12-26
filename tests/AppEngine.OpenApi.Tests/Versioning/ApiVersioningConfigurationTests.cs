using System.Net;
using Asp.Versioning;
using Asp.Versioning.Builder;
using AppEngine.OpenApi.DependencyInjection;
using AppEngine.OpenApi.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;

namespace AppEngine.OpenApi.Tests.Versioning;

/// <summary>
/// Test che la configurazione del versionamento (reader per segmento di URL) arrivi davvero ad Asp.Versioning.
/// </summary>
public sealed class ApiVersioningConfigurationTests
{
    [Fact]
    public async Task AddVersioningApi_UrlSegmentReader_RoutesVersionFromPath()
    {
        await using var app = await BuildAppAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync("/api/v1/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AddVersioningApi_UrlSegmentReader_IgnoresVersionInQueryString()
    {
        await using var app = await BuildAppAsync();

        // La route non contiene la versione: con il reader per segmento di URL la query string non la risolve.
        using var client = app.GetTestClient();
        var response = await client.GetAsync("/ping?api-version=1.0");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<WebApplication> BuildAppAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>());

        builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), [], null);

        var app = builder.Build();

        var versionSet = app.NewApiVersionSet().HasApiVersion(new ApiVersion(1, 0)).Build();
        app.MapGet("/api/v{version:apiVersion}/ping", () => Results.Ok())
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0));
        app.MapGet("/ping", () => Results.Ok())
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0));

        await app.StartAsync();
        return app;
    }
}
