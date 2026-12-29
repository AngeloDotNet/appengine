namespace AppEngine.Security.Tests;

public sealed class SecurityHeadersTests
{
    private static Task<WebApplication> StartAsync(Action<SecurityHeadersOptions>? configure = null)
        => TestApp.StartAsync(
            services => services.AddProblemDetails().AddSecurityHeaders(configure),
            app =>
            {
                app.UseSecurityHeaders();
                app.UseExceptionHandler();
                app.MapGet("/json", () => Results.Ok(new { Value = 1 }));
                app.MapGet("/html", () => Results.Content("<p>ok</p>", "text/html"));
                app.MapGet("/boom", string () => throw new InvalidOperationException("boom"));
                app.MapGet("/own", (HttpContext context) =>
                {
                    context.Response.Headers.XFrameOptions = "SAMEORIGIN";
                    context.Response.Headers.CacheControl = "max-age=60";

                    return Results.Ok();
                });
            });

    private static string? Header(HttpResponseMessage response, string name)
        => response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;

    [Theory]
    [InlineData("/json", HttpStatusCode.OK)]
    [InlineData("/missing", HttpStatusCode.NotFound)]
    [InlineData("/boom", HttpStatusCode.InternalServerError)]
    public async Task Every_response_has_the_default_headers(string path, HttpStatusCode status)
    {
        await using var app = await StartAsync();

        var response = await app.GetTestClient().SendAsync(path);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
        Assert.Contains("camera=()", Header(response, "Permissions-Policy"));
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public async Task Html_responses_get_a_policy_that_does_not_block_scripts()
    {
        await using var app = await StartAsync();

        var response = await app.GetTestClient().SendAsync("/html");

        Assert.Equal("frame-ancestors 'none'; base-uri 'self'; object-src 'none'", Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public async Task Headers_set_by_the_endpoint_are_kept()
    {
        await using var app = await StartAsync();

        var response = await app.GetTestClient().SendAsync("/own", user: "anna");

        Assert.Equal("SAMEORIGIN", Header(response, "X-Frame-Options"));
        Assert.Equal("max-age=60", Header(response, "Cache-Control"));
    }

    [Fact]
    public async Task Only_authenticated_responses_are_not_stored()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();

        var authenticated = await client.SendAsync("/json", user: "anna");
        var anonymous = await client.SendAsync("/json");

        Assert.Equal("no-store", Header(authenticated, "Cache-Control"));
        Assert.Null(Header(anonymous, "Cache-Control"));
    }

    [Fact]
    public async Task An_empty_value_leaves_the_header_out()
    {
        await using var app = await StartAsync(options => options.FrameOptions = null);

        var response = await app.GetTestClient().SendAsync("/json");

        Assert.Null(Header(response, "X-Frame-Options"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
    }

    [Fact]
    public async Task A_value_with_line_breaks_stops_the_startup()
    {
        await Assert.ThrowsAsync<OptionsValidationException>(
            () => StartAsync(options => options.ReferrerPolicy = "no-referrer\r\nSet-Cookie: a=b"));
    }

    [Fact]
    public async Task A_value_with_non_ascii_characters_stops_the_startup()
    {
        await Assert.ThrowsAsync<OptionsValidationException>(
            () => StartAsync(options => options.PermissionsPolicy = "camera=\u2019"));
    }
}
