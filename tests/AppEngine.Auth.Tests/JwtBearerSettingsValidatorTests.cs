namespace AppEngine.Auth.Tests;

public class JwtBearerSettingsValidatorTests
{
    private const string Key = "unit-test-signing-key-with-at-least-32-bytes!!";

    private static JwtBearerSettings ValidSettings() => new() { SecurityKey = Key, ExpirationTime = TimeSpan.FromMinutes(15) };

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
    [InlineData(null)]
    [InlineData("00:00:00")]
    [InlineData("-00:01:00")]
    public void Validate_MissingOrNonPositiveExpirationTime_Fails(string? value)
    {
        // Senza una durata i token non avrebbero una scadenza reale: l'applicazione non deve avviarsi.
        var settings = ValidSettings();
        settings.ExpirationTime = value is null ? null : TimeSpan.Parse(value, CultureInfo.InvariantCulture);

        AssertFailed(settings, nameof(JwtBearerSettings.ExpirationTime));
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

    [Theory]
    [InlineData(SecurityAlgorithms.HmacSha256, 31, false)]
    [InlineData(SecurityAlgorithms.HmacSha256, 32, true)]
    [InlineData(SecurityAlgorithms.HmacSha384, 47, false)]
    [InlineData(SecurityAlgorithms.HmacSha384, 48, true)]
    [InlineData(SecurityAlgorithms.HmacSha512, 63, false)]
    [InlineData(SecurityAlgorithms.HmacSha512, 64, true)]
    public void Validate_HmacKeyLength_FollowsAlgorithmMinimum(string algorithm, int keyBytes, bool expectedValid)
    {
        var settings = new JwtBearerSettings { Algorithm = algorithm, SecurityKey = new string('k', keyBytes), ExpirationTime = TimeSpan.FromMinutes(15) };

        var result = new JwtBearerSettingsValidator().Validate(null, settings);

        Assert.Equal(expectedValid, result.Succeeded);
    }

    [Fact]
    public void Validate_ShortHmacKey_MessageDoesNotContainTheKey()
    {
        // Una chiave riconoscibile: se finisse nel messaggio, il test lo troverebbe.
        const string shortKey = "secret-short-key";
        var settings = new JwtBearerSettings { SecurityKey = shortKey };

        var result = new JwtBearerSettingsValidator().Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains(nameof(JwtBearerSettings.SecurityKey), StringComparison.Ordinal));
        Assert.DoesNotContain(result.Failures, failure => failure.Contains(shortKey, StringComparison.Ordinal));
    }

    [Fact]
    public void AddSimpleAuthentication_ShortHmacKey_ThrowsOptionsValidationException()
    {
        // Una chiave di un byte non deve avviare l'applicazione.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtSettings:JwtBearer:SecurityKey"] = "a" })
            .Build();
        var services = new ServiceCollection();

        Assert.Throws<OptionsValidationException>(() => services.AddSimpleAuthentication(configuration, "JwtSettings"));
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
            .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtSettings:JwtBearer:SecurityKey"] = Key, ["JwtSettings:JwtBearer:ExpirationTime"] = "00:15:00" })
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
