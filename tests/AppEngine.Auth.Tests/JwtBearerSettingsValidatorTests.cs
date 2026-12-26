using AppEngine.Auth.JwtBearer.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppEngine.Auth.Tests;

public class JwtBearerSettingsValidatorTests
{
    private const string Key = "unit-test-signing-key-with-at-least-32-bytes!!";

    private static JwtBearerSettings ValidSettings() => new() { SecurityKey = Key };

    private static void AssertFailed(JwtBearerSettings settings, string expectedFragment)
    {
        var result = new JwtBearerSettingsValidator().Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains(expectedFragment, StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_CompleteSettings_Succeeds()
    {
        var result = new JwtBearerSettingsValidator().Validate(null, ValidSettings());

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankSecurityKey_Fails(string? key)
    {
        var settings = ValidSettings();
        settings.SecurityKey = key!;

        AssertFailed(settings, nameof(JwtBearerSettings.SecurityKey));
    }

    [Fact]
    public void Validate_NegativeClockSkew_Fails()
    {
        var settings = ValidSettings();
        settings.ClockSkew = TimeSpan.FromSeconds(-1);

        AssertFailed(settings, nameof(JwtBearerSettings.ClockSkew));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_NonPositiveMaxTokenSize_Fails(int size)
    {
        var settings = ValidSettings();
        settings.MaxTokenSizeBytes = size;

        AssertFailed(settings, nameof(JwtBearerSettings.MaxTokenSizeBytes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_NonPositiveMaxClaims_Fails(int claims)
    {
        var settings = ValidSettings();
        settings.MaxClaims = claims;

        AssertFailed(settings, nameof(JwtBearerSettings.MaxClaims));
    }

    [Fact]
    public void AddSimpleAuthentication_MissingSecurityKey_ThrowsOptionsValidationException()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtSettings:JwtBearer:SchemeName"] = "Bearer" })
            .Build();
        var services = new ServiceCollection();

        Assert.Throws<OptionsValidationException>(() => services.AddSimpleAuthentication(configuration, "JwtSettings"));
    }

    [Fact]
    public void AddSimpleAuthentication_ValidSettings_RegistersOptions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtSettings:JwtBearer:SecurityKey"] = Key })
            .Build();
        var services = new ServiceCollection();

        services.AddSimpleAuthentication(configuration, "JwtSettings");
        using var provider = services.BuildServiceProvider();

        var settings = provider.GetRequiredService<IOptions<JwtBearerSettings>>().Value;
        Assert.Equal(Key, settings.SecurityKey);
        Assert.Equal(8192, settings.MaxTokenSizeBytes);
        Assert.Equal(64, settings.MaxClaims);
    }
}
