namespace AppEngine.Localization.Tests;

public class ClientTimeZoneRegistrationTests
{
    [Fact]
    public void AddClientTimeZone_ResolvesServiceAndTimeProvider()
    {
        using var provider = new ServiceCollection().AddClientTimeZone().BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        Assert.IsType<TimeZoneService>(scope.ServiceProvider.GetRequiredService<ITimeZoneService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ClientTimeProvider>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>());
    }

    [Fact]
    public void AddClientTimeZone_RequestHeader_SetsLocalTimeZone()
    {
        using var provider = new ServiceCollection().AddClientTimeZone().BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var context = new DefaultHttpContext();
        context.Request.Headers[TimeZoneService.HeaderKey] = "Europe/Rome";
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = context;

        var clock = scope.ServiceProvider.GetRequiredService<ClientTimeProvider>();

        Assert.Equal(TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome"), clock.LocalTimeZone);
    }

    [Fact]
    public void AddClientTimeZone_RegisteredTimeProvider_IsUsedAsClock()
    {
        var now = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var services = new ServiceCollection().AddSingleton<TimeProvider>(new FixedTimeProvider(now));
        using var provider = services.AddClientTimeZone().BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var clock = scope.ServiceProvider.GetRequiredService<ClientTimeProvider>();

        Assert.Equal(now, clock.GetUtcNow());
    }

    [Fact]
    public void AddClientTimeZone_ServiceAlreadyRegistered_IsNotReplaced()
    {
        var services = new ServiceCollection().AddScoped<ITimeZoneService, CustomTimeZoneService>();
        using var provider = services.AddClientTimeZone().AddClientTimeZone().BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        Assert.IsType<CustomTimeZoneService>(Assert.Single(scope.ServiceProvider.GetServices<ITimeZoneService>()));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class CustomTimeZoneService : ITimeZoneService
    {
        public string? GetTimeZoneHeaderValue() => null;

        public TimeZoneInfo? GetTimeZone() => null;
    }
}
