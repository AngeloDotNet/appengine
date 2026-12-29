namespace AppEngine.OpenApi.Tests;

public class ApiDocsSettingsStartupTests
{
    [Fact]
    public void An_unreadable_ApiDocs_value_stops_the_startup()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ApiDocs:EnabledLicense"] = "maybe" }).Build();
        var services = new ServiceCollection();
        services.AddVersioningApi(["v1"], configuration, new OpenApiOptionSettings(), []);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }
}
