using AppEngine.Tools.DependencyInjection;
using AppEngine.Tools.Settings;
using Microsoft.AspNetCore.Builder;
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
}
