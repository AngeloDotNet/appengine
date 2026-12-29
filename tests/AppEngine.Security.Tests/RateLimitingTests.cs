namespace AppEngine.Security.Tests;

public sealed class RateLimitingTests
{
    private static Task<WebApplication> StartAsync(Action<RateLimitingOptions>? configure = null)
        => TestApp.StartAsync(
            services => services.AddDefaultRateLimiting(configure ?? (options =>
            {
                options.AnonymousPermitLimit = 2;
                options.AuthenticatedPermitLimit = 3;
                options.StrictPermitLimit = 1;
            })),
            app =>
            {
                app.UseRateLimiter();
                app.MapGet("/items", () => Results.Ok());
                app.MapGet("/login", () => Results.Ok()).RequireRateLimiting(RateLimitPolicyNames.Strict);
            });

    private static async Task<HttpStatusCode[]> RepeatAsync(HttpClient client, int times, string path = "/items",
        string? user = null, string? address = null)
    {
        var statuses = new HttpStatusCode[times];
        for (var i = 0; i < times; i++)
        {
            statuses[i] = (await client.SendAsync(path, user, address)).StatusCode;
        }

        return statuses;
    }

    [Fact]
    public async Task Over_the_limit_the_response_is_429_with_retry_after_and_problem_details()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();
        await RepeatAsync(client, 2, address: "10.0.0.1");

        var response = await client.SendAsync("/items", address: "10.0.0.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.InRange(response.Headers.RetryAfter!.Delta!.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(429, problem.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task A_forged_forwarded_header_does_not_reset_the_count()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();
        await RepeatAsync(client, 2, address: "10.0.0.1");

        var response = await client.SendAsync("/items", address: "10.0.0.1", forwardedFor: "203.0.113.9");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Users_have_their_own_limit_even_from_the_same_address()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();

        var anna = await RepeatAsync(client, 4, user: "anna", address: "10.0.0.1");
        var luca = await client.SendAsync("/items", user: "luca", address: "10.0.0.1");
        var anonymous = await client.SendAsync("/items", address: "10.0.0.1");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], anna);
        Assert.Equal(HttpStatusCode.OK, luca.StatusCode);
        Assert.Equal(HttpStatusCode.OK, anonymous.StatusCode);
    }

    [Theory]
    [InlineData("2001:db8:1:1::1", "2001:db8:1:1:ffff::2", HttpStatusCode.TooManyRequests)]
    [InlineData("2001:db8:1:1::1", "2001:db8:1:2::1", HttpStatusCode.OK)]
    [InlineData("10.0.0.1", "::ffff:10.0.0.1", HttpStatusCode.TooManyRequests)]
    [InlineData("10.0.0.1", "10.0.0.2", HttpStatusCode.OK)]
    public async Task Addresses_of_the_same_client_share_the_count(string first, string second, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();
        await RepeatAsync(client, 2, address: first);

        var response = await client.SendAsync("/items", address: second);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task The_strict_policy_counts_by_address_whatever_the_user()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();
        await client.SendAsync("/login", user: "anna", address: "10.0.0.1");

        var response = await client.SendAsync("/login", user: "luca", address: "10.0.0.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Registering_twice_does_not_break_the_startup()
    {
        await using var app = await TestApp.StartAsync(
            services => services.AddDefaultRateLimiting().AddDefaultRateLimiting(),
            app =>
            {
                app.UseRateLimiter();
                app.MapGet("/items", () => Results.Ok());
            });

        var response = await app.GetTestClient().SendAsync("/items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_global_limiter_of_the_application_is_kept()
    {
        await using var app = await TestApp.StartAsync(
            services => services.AddRateLimiter(limiter => limiter.GlobalLimiter =
                    PartitionedRateLimiter.Create<HttpContext, string>(_ => RateLimitPartition.GetFixedWindowLimiter("app",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 1, Window = TimeSpan.FromMinutes(1) })))
                .AddDefaultRateLimiting(),
            app =>
            {
                app.UseRateLimiter();
                app.MapGet("/items", () => Results.Ok());
            });
        var client = app.GetTestClient();
        await client.SendAsync("/items");

        var response = await client.SendAsync("/items");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(1, 0)]
    public async Task Invalid_limits_stop_the_startup(int permits, int seconds)
    {
        await Assert.ThrowsAsync<OptionsValidationException>(() => StartAsync(options =>
        {
            options.AnonymousPermitLimit = permits;
            options.Window = TimeSpan.FromSeconds(seconds);
        }));
    }
}
