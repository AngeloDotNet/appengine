namespace AppEngine.Caching.Tests;

public sealed class DistributedSettingsTests
{
    [Theory]
    [InlineData("DefaultEntryOptions:DistributedCacheDuration", "00:05:00")]
    [InlineData("DistributedCacheCircuitBreakerDuration", "00:00:05")]
    [InlineData("EnableAutoRecovery", "true")]
    public void DistributedCache_AcceptsItsSettings(string key, string value)
        => Start(Configuration("Caching:", (key, value)), builder => builder.AllowDistributedCacheSettings());

    [Theory]
    [InlineData("BackplaneChannelPrefix", "x")]
    [InlineData("DefaultEntryOptions:SkipBackplaneNotifications", "true")]
    [InlineData("EnableAutoRecovery", "true")]
    public void Backplane_AcceptsItsSettings(string key, string value)
        => Start(Configuration("Caching:", (key, value)), builder => builder.AllowBackplaneSettings());

    [Theory]
    [InlineData("BackplaneChannelPrefix", "x", false)]
    [InlineData("DefaultEntryOptions:DistributedCacheDuration", "00:05:00", true)]
    public void OneLevel_DoesNotAcceptTheSettingsOfTheOther(string key, string value, bool backplane)
        => Assert.Throws<OptionsValidationException>(() => Start(
            Configuration("Caching:", (key, value)),
            builder => _ = backplane ? builder.AllowBackplaneSettings() : builder.AllowDistributedCacheSettings()));

    [Theory]
    [InlineData("DefaultEntryOptions:DistributedCacheDuration", "00:00:00")]
    [InlineData("DefaultEntryOptions:DistributedCacheFailSafeMaxDuration", "-00:00:01")]
    [InlineData("DefaultEntryOptions:DistributedCacheSoftTimeout", "-00:00:05")]
    [InlineData("DefaultEntryOptions:DistributedCacheHardTimeout", "-00:00:05")]
    [InlineData("DistributedCacheCircuitBreakerDuration", "-00:00:01")]
    [InlineData("BackplaneCircuitBreakerDuration", "-00:00:01")]
    [InlineData("AutoRecoveryDelay", "-00:00:01")]
    public void InvalidDistributedValue_FailsAtStartup(string key, string value)
    {
        var exception = Assert.Throws<OptionsValidationException>(() => Start(
            Configuration("Caching:", (key, value)),
            builder => builder.AllowDistributedCacheSettings().AllowBackplaneSettings()));

        Assert.Contains("Caching:" + key, exception.Message);
    }

    [Fact]
    public void Acceptance_IsLimitedToTheCacheThatAsksForIt()
    {
        var services = new ServiceCollection();
        var configuration = Configuration("Caching:reports:", ("EnableAutoRecovery", "true"));
        services.AddEngineCaching(Configuration("Caching:", ("EnableAutoRecovery", "true"))).AllowDistributedCacheSettings();
        services.AddEngineCaching("reports", configuration);
        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains("Caching:reports:EnableAutoRecovery", Assert.Single(exception.Failures));
    }

    [Fact]
    public void NamedCache_AcceptsItsSettings()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching("reports", Configuration("Caching:reports:", ("EnableAutoRecovery", "true")))
            .AllowDistributedCacheSettings();
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
    }

    private static void Start(IConfiguration configuration, Action<IFusionCacheBuilder> attach)
    {
        var services = new ServiceCollection();
        attach(services.AddEngineCaching(configuration));
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
    }

    private static IConfiguration Configuration(string section, (string Key, string Value) change)
        => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [section + "CacheKeyPrefix"] = "app:",
            [section + "DefaultEntryOptions:Duration"] = "00:05:00",
            [section + change.Key] = change.Value,
        }).Build();
}
