namespace AppEngine.Localization.Tests;

public class TimeZoneServiceTests
{
    private static TimeZoneService Create(string? headerValue, bool withHttpContext = true)
    {
        var accessor = new HttpContextAccessor();

        if (withHttpContext)
        {
            var context = new DefaultHttpContext();
            if (headerValue is not null)
            {
                context.Request.Headers[TimeZoneService.HeaderKey] = headerValue;
            }

            accessor.HttpContext = context;
        }

        return new TimeZoneService(accessor);
    }

    [Fact]
    public void HeaderKey_IsExpectedValue() =>
        Assert.Equal("x-time-zone", TimeZoneService.HeaderKey);

    [Theory]
    [InlineData("UTC")]
    [InlineData("Europe/Rome")]
    public void GetTimeZone_ValidId_ReturnsTimeZone(string id)
    {
        var timeZone = Create(id).GetTimeZone();

        Assert.NotNull(timeZone);
    }

    [Fact]
    public void GetTimeZone_HeaderMissing_ReturnsNull() =>
        Assert.Null(Create(null).GetTimeZone());

    [Fact]
    public void GetTimeZone_NoHttpContext_ReturnsNull() =>
        Assert.Null(Create(null, withHttpContext: false).GetTimeZone());

    [Theory]
    [InlineData("Not/AZone")]
    [InlineData("")]
    [InlineData("../../etc/passwd")]
    [InlineData("UTC\r\nInjected: header")]
    [InlineData("' OR 1=1 --")]
    public void GetTimeZone_InvalidOrMaliciousValue_ReturnsNull(string value) =>
        Assert.Null(Create(value).GetTimeZone());

    [Fact]
    public void GetTimeZone_VeryLongValue_ReturnsNull() =>
        Assert.Null(Create(new string('a', 100_000)).GetTimeZone());

    [Fact]
    public void GetTimeZoneHeaderValue_ReturnsRawHeader() =>
        Assert.Equal("Europe/Rome", Create("Europe/Rome").GetTimeZoneHeaderValue());

    [Fact]
    public void GetTimeZoneHeaderValue_HeaderMissing_ReturnsNull() =>
        Assert.Null(Create(null).GetTimeZoneHeaderValue());

    [Theory]
    [InlineData("+01:00")]
    [InlineData("-05:00")]
    [InlineData("UTC+1")]
    [InlineData("Europe/Rome,UTC")]
    [InlineData("Europe/../UTC")]
    public void GetTimeZone_OffsetOrComposedValue_ReturnsNull(string value) =>
        Assert.Null(Create(value).GetTimeZone());

    [Fact]
    public void GetTimeZone_IsResolvedOncePerRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[TimeZoneService.HeaderKey] = "Europe/Rome";
        var service = new TimeZoneService(new HttpContextAccessor { HttpContext = context });

        var first = service.GetTimeZone();
        context.Request.Headers[TimeZoneService.HeaderKey] = "UTC";

        Assert.Same(first, service.GetTimeZone());
    }

    [Fact]
    public void ClientTimeProvider_UsesInjectedClockAndClientZone()
    {
        var now = new DateTimeOffset(2025, 3, 4, 10, 0, 0, TimeSpan.Zero);
        var provider = new ClientTimeProvider(Create("Europe/Rome"), new FixedTimeProvider(now));

        Assert.Equal(now, provider.GetUtcNow());
        Assert.Equal(now.ToOffset(TimeSpan.FromHours(1)), provider.GetLocalNow());
    }

    [Fact]
    public void ClientTimeProvider_InvalidHeader_FallsBackToUtc() =>
        Assert.Equal(TimeZoneInfo.Utc, new ClientTimeProvider(Create("Not/AZone")).LocalTimeZone);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Theory]
    [InlineData("W. Europe Standard Time")]
    [InlineData("Eastern Standard Time")]
    public void GetTimeZone_WindowsId_ReturnsNull(string value) =>
        Assert.Null(Create(value).GetTimeZone());
}
