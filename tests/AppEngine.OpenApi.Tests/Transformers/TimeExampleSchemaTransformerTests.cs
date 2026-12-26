using Asp.Versioning;
using Asp.Versioning.Builder;
using AppEngine.OpenApi.DependencyInjection;
using AppEngine.OpenApi.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.OpenApi.Tests.Transformers;

/// <summary>
/// Test dell'esempio di orario generato per i tipi <see cref="TimeSpan"/> nel documento OpenAPI, con un orologio fisso.
/// </summary>
public sealed class TimeExampleSchemaTransformerTests
{
    [Fact]
    public async Task AddTimeExamples_UsesInjectedTimeProvider_ForExampleValue()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 26, 10, 20, 30, TimeSpan.Zero));

        var json = await GetDocumentAsync(clock);

        // L'esempio arriva da TimeProvider e usa la proprietà non obsoleta "examples".
        Assert.Contains("\"examples\"", json);
        Assert.Contains("10:20:30", json);
    }

    [Fact]
    public async Task AddTimeExamples_WithSameClock_ProducesSameDocument()
    {
        var first = await GetDocumentAsync(new FixedTimeProvider(new DateTimeOffset(2026, 12, 26, 10, 20, 30, TimeSpan.Zero)));
        var second = await GetDocumentAsync(new FixedTimeProvider(new DateTimeOffset(2026, 12, 26, 10, 20, 30, TimeSpan.Zero)));

        Assert.Equal(first, second);
    }

    private static async Task<string> GetDocumentAsync(TimeProvider clock)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>());

        builder.Services.AddSingleton(clock);
        builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings { AddTimeExamples = true }, [], null);

        await using var app = builder.Build();

        var versionSet = app.NewApiVersionSet().HasApiVersion(new ApiVersion(1, 0)).Build();
        app.MapGet("/duration", () => TimeSpan.FromMinutes(5))
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0));
        app.MapOpenApi("/openapi/{documentName}.json");

        await app.StartAsync();
        using var client = app.GetTestClient();
        var json = await client.GetStringAsync("/openapi/v1.json");
        await app.StopAsync();

        return json;
    }

    /// <summary>
    /// Orologio fisso e in UTC, per rendere deterministico il documento generato.
    /// </summary>
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => now;

        /// <inheritdoc />
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
