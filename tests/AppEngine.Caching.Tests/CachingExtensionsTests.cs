namespace AppEngine.Caching.Tests;

public sealed class CachingExtensionsTests
{
    [Fact]
    public async Task AddEngineCaching_CodeOnly_ResolvesCacheThatStoresValues()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Valid);
        await using var provider = services.BuildServiceProvider();

        var cache = provider.GetRequiredService<IFusionCache>();
        await cache.SetAsync("key", "value");

        Assert.Equal("value", await cache.GetOrDefaultAsync<string>("key"));
        Assert.Equal(TimeSpan.FromMinutes(1), cache.DefaultEntryOptions.Duration);
        Assert.False(cache.HasDistributedCache);
        Assert.False(cache.HasBackplane);
    }

    [Fact]
    public async Task AddEngineCaching_Configuration_AppliesPrefixAndDuration()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var services = new ServiceCollection();
        services.AddEngineCaching(Configuration()).WithMemoryCache(memory);
        await using var provider = services.BuildServiceProvider();

        var cache = provider.GetRequiredService<IFusionCache>();
        await cache.SetAsync("key", "value");

        Assert.Equal(TimeSpan.FromMinutes(5), cache.DefaultEntryOptions.Duration);
        Assert.True(memory.TryGetValue("app:key", out _));
    }

    [Fact]
    public void AddEngineCaching_Code_OverridesConfiguration()
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(Configuration(), o => o.DefaultEntryOptions.Duration = TimeSpan.FromHours(1));
        using var provider = services.BuildServiceProvider();

        Assert.Equal(TimeSpan.FromHours(1), provider.GetRequiredService<IFusionCache>().DefaultEntryOptions.Duration);
    }

    [Theory]
    [InlineData(typeof(FusionCacheOptions), "")]
    [InlineData(typeof(FusionCacheEntryOptions), "DefaultEntryOptions:")]
    public void AddEngineCaching_EveryMemoryOption_IsBoundFromConfiguration(Type type, string path)
    {
        foreach (var property in type.GetProperties().Where(IsMemoryOption))
        {
            var defaults = new FusionCacheOptions();
            var expected = OtherValue(property, Target(defaults, type));
            var text = Convert.ToString(expected, CultureInfo.InvariantCulture)!;

            var options = Resolve(Configuration((path + property.Name, text)));

            Assert.True(Equals(expected, property.GetValue(Target(options, type))), property.Name);
        }
    }

    [Theory]
    [InlineData("CacheKeyPrefix", "  ")]
    [InlineData("DefaultEntryOptions:Duration", "00:00:00")]
    [InlineData("DefaultEntryOptions:Duration", "-00:05:00")]
    [InlineData("DefaultEntryOptions:FailSafeMaxDuration", "-00:00:01")]
    [InlineData("DefaultEntryOptions:FactorySoftTimeout", "-00:00:05")]
    [InlineData("DefaultEntryOptions:MemoryCacheDuration", "00:00:00")]
    [InlineData("DefaultEntryOptions:EagerRefreshThreshold", "1.5")]
    [InlineData("DefaultEntryOptions:Size", "-1")]
    [InlineData("TagsDefaultEntryOptions:Duration", "00:00:00")]
    [InlineData("DefaultEntryOptions:DistributedCacheDuration", "00:05:00")]
    [InlineData("DefaultEntryOptions:SkipBackplaneNotifications", "true")]
    [InlineData("EnableAutoRecovery", "true")]
    [InlineData("backplanechannelprefix", "x")]
    public void AddEngineCaching_InvalidConfiguration_FailsAtStartup(string key, string value)
    {
        var exception = Assert.Throws<OptionsValidationException>(() => Start(Configuration((key, value))));

        Assert.Contains(key.Split(':')[^1], exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("DefaultEntryOptions:Duration", "soon")]
    [InlineData("DefaultEntryOptions:Priority", "<script>")]
    [InlineData("DefaultEntryOptions:Durtion", "00:05:00")]
    public void AddEngineCaching_UnreadableOrUnknownKey_FailsAtStartup(string key, string value)
        => Assert.Throws<InvalidOperationException>(() => Start(Configuration((key, value))));

    [Theory]
    [InlineData("CacheKeyPrefix")]
    [InlineData("DefaultEntryOptions:Duration")]
    public void AddEngineCaching_MissingRequiredValue_FailsAtStartup(string key)
    {
        var exception = Assert.Throws<OptionsValidationException>(() => Start(Configuration((key, null))));

        Assert.Contains("Caching:" + key, exception.Message);
    }

    [Fact]
    public void AddEngineCaching_InfiniteTimeout_IsAccepted()
        => Start(Configuration(("DefaultEntryOptions:FactoryHardTimeout", "-00:00:00.001")));

    [Fact]
    public void AddEngineCaching_NullArguments_Throw()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => CachingExtensions.AddEngineCaching(null!, Valid));
        Assert.Throws<ArgumentNullException>(() => services.AddEngineCaching((Action<FusionCacheOptions>)null!));
        Assert.Throws<ArgumentNullException>(() => services.AddEngineCaching((IConfiguration)null!));
    }

    private static void Valid(FusionCacheOptions options)
    {
        options.CacheKeyPrefix = "app:";
        options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(1);
    }

    private static IConfiguration Configuration(params (string Key, string? Value)[] changes)
    {
        var values = new Dictionary<string, string?>
        {
            ["Caching:CacheKeyPrefix"] = "app:",
            ["Caching:DefaultEntryOptions:Duration"] = "00:05:00",
        };

        foreach (var (key, value) in changes)
        {
            values["Caching:" + key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static FusionCacheOptions Resolve(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(configuration);
        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<FusionCacheOptions>>().Value;
    }

    private static void Start(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddEngineCaching(configuration);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
    }

    private static object Target(FusionCacheOptions options, Type type)
        => type == typeof(FusionCacheOptions) ? options : options.DefaultEntryOptions;

    private static bool IsMemoryOption(PropertyInfo property)
        => property.SetMethod is { IsPublic: true }
            && !property.IsDefined(typeof(ObsoleteAttribute))
            && property.Name is not (nameof(FusionCacheOptions.CacheName) or nameof(FusionCacheOptions.DefaultEntryOptions)
                or nameof(FusionCacheOptions.TagsDefaultEntryOptions) or nameof(FusionCacheOptions.DefaultEntryOptionsProvider)
                or nameof(FusionCacheOptions.InternalStrings))
            && !new[] { "Distributed", "Backplane", "AutoRecovery", "Serializ" }.Any(property.Name.Contains);

    private static object OtherValue(PropertyInfo property, object target)
    {
        var current = property.GetValue(target);
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        if (type.IsEnum)
        {
            return Enum.GetValues(type).Cast<object>().First(value => !value.Equals(current));
        }

        return current switch
        {
            bool flag => !flag,
            _ when type == typeof(TimeSpan) => TimeSpan.FromSeconds(7),
            _ when type == typeof(float) => 0.5f,
            _ when type == typeof(long) => 5L,
            _ when type == typeof(string) => "other:",
            _ => throw new NotSupportedException($"{property.Name}: {type.Name}"),
        };
    }
}
