using Microsoft.AspNetCore.Hosting;

namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test di RequireFeature e ConsumeQuota su un'applicazione in memoria.
/// </summary>
public sealed class EndpointTests : LicensingTestBase
{
    private WebApplication app = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<TimeProvider>(Clock);
        builder.Services.AddDbContext<AppContextForTests>(UseDatabase);
        builder.Services.AddEngineLicensing<AppContextForTests>(builder.Configuration);
        builder.Services.AddAuthentication("header").AddScheme<AuthenticationSchemeOptions, HeaderAuthentication>("header", null);
        app = builder.Build();
        app.UseExceptionHandler(errors => errors.Run(_ => Task.CompletedTask));
        app.MapGet("/export", () => "ok").RequireFeature("export");
        app.MapGet("/import", () => "ok").RequireFeature("import");
        app.MapGet("/report", () => "ok").ConsumeQuota(Reports);
        app.MapGet("/bad", Results<Ok, BadRequest> () => TypedResults.BadRequest()).ConsumeQuota(Reports);
        app.MapGet("/status", (HttpContext http) => { http.Response.StatusCode = 409; }).ConsumeQuota(Reports);
        app.MapGet("/forbid", () => TypedResults.Forbid()).ConsumeQuota(Reports);
        app.MapGet("/challenge", () => TypedResults.Challenge()).ConsumeQuota(Reports);
        app.MapGet("/boom", string () => throw new InvalidOperationException("boom")).ConsumeQuota(Reports);
        await app.StartAsync();
        await PlanAsync(limit: 1);
        await OrganizationAsync(1, "anna");
    }

    public override async Task DisposeAsync()
    {
        await app.DisposeAsync();
        await base.DisposeAsync();
    }

    [Theory]
    [InlineData("/export", "anna", HttpStatusCode.OK)]
    [InlineData("/export", "bruno", HttpStatusCode.Forbidden)]
    [InlineData("/export", null, HttpStatusCode.Unauthorized)]
    [InlineData("/import", "anna", HttpStatusCode.Forbidden)]
    [InlineData("/report", "bruno", HttpStatusCode.Forbidden)]
    [InlineData("/report", null, HttpStatusCode.Unauthorized)]
    public async Task The_endpoint_answers_according_to_the_license(string path, string? user, HttpStatusCode expected)
        => Assert.Equal(expected, await GetAsync(path, user));

    [Fact]
    public async Task The_quota_is_consumed_until_it_ends()
    {
        Assert.Equal(HttpStatusCode.OK, await GetAsync("/report", "anna"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await GetAsync("/report", "anna"));
    }

    [Theory]
    [InlineData("/bad", HttpStatusCode.BadRequest)]
    [InlineData("/status", HttpStatusCode.Conflict)]
    [InlineData("/boom", HttpStatusCode.InternalServerError)]
    [InlineData("/forbid", HttpStatusCode.Forbidden)]
    [InlineData("/challenge", HttpStatusCode.Unauthorized)]
    public async Task A_failed_request_gives_the_unit_back(string path, HttpStatusCode expected)
    {
        Assert.Equal(expected, await GetAsync(path, "anna"));
        Assert.Equal(HttpStatusCode.OK, await GetAsync("/report", "anna"));
    }

    private async Task<HttpStatusCode> GetAsync(string path, string? user)
    {
        using var client = app.GetTestClient();

        if (user is not null)
        {
            client.DefaultRequestHeaders.Add("X-User", user);
        }

        using var response = await client.GetAsync(path);

        return response.StatusCode;
    }

    internal sealed class HeaderAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var user = Request.Headers["X-User"].ToString();

            return Task.FromResult(user.Length == 0
                ? AuthenticateResult.NoResult()
                : AuthenticateResult.Success(new AuthenticationTicket(User(user), Scheme.Name)));
        }
    }
}
