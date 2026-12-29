using AppEngine.Tools.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppEngine.Tools.Tests;

public class ConfigureAndGetTests
{
    private static IConfiguration Settings(string name) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Sample:Name"] = name }).Build();

    [Fact]
    public void A_registered_validator_runs_at_startup()
    {
        var services = new ServiceCollection();
        var settings = services.ConfigureAndGet<Sample>(Settings(""), "Sample");
        services.AddSingleton<IValidateOptions<Sample>>(new ValidateOptions<Sample>(null, sample => sample.Name.Length > 0, "Name is required."));
        using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("Name is required.", error.Message);
        Assert.Equal("", settings!.Name);
    }

    [Fact]
    public void The_values_are_returned_and_bound_to_the_options()
    {
        var services = new ServiceCollection();

        var settings = services.ConfigureAndGet<Sample>(Settings("orders"), "Sample");

        using var provider = services.BuildServiceProvider();
        Assert.Equal("orders", settings!.Name);
        Assert.Equal("orders", provider.GetRequiredService<IOptions<Sample>>().Value.Name);
    }

    private sealed class Sample
    {
        public string Name { get; set; } = "";
    }
}
