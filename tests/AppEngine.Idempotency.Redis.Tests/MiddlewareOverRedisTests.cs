namespace AppEngine.Idempotency.Redis.Tests;

public sealed class MiddlewareOverRedisTests
{
    [RealRedisFact]
    public async Task RepeatedRequest_OnAnotherInstance_GetsTheSavedResponse()
    {
        var prefix = $"test-{Guid.NewGuid():N}:";
        var calls = 0;
        await using var first = await StartAsync(prefix, () => Interlocked.Increment(ref calls));
        await using var second = await StartAsync(prefix, () => Interlocked.Increment(ref calls));

        using var one = await PostAsync(first, "{\"item\":1}");
        using var repeated = await PostAsync(second, "{\"item\":1}");
        using var reused = await PostAsync(second, "{\"item\":2}");

        Assert.Equal(1, calls);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(await one.Content.ReadAsStringAsync(), await repeated.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, reused.StatusCode);
    }

    private static async Task<WebApplication> StartAsync(string prefix, Func<int> next)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Configuration.AddConfiguration(RealRedisFactAttribute.Configuration());
        builder.Configuration["Idempotency:KeyPrefix"] = prefix;
        builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, UserAuthenticationHandler>("Test", null);
        builder.Services.AddAuthorization();
        builder.Services.AddEngineIdempotency(builder.Configuration).AddEngineRedisIdempotencyStore(builder.Configuration);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEngineIdempotency();
        app.MapPost("/orders", () => $"order {next()}").WithEngineIdempotency();
        await app.StartAsync();

        return app;
    }

    private static async Task<HttpResponseMessage> PostAsync(WebApplication app, string body)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders");
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        request.Headers.Add("Idempotency-Key", "key-1");

        return await client.SendAsync(request);
    }

    // Autenticazione finta: ogni richiesta è di alice
    private sealed class UserAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "alice")], Scheme.Name));

            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(user, Scheme.Name)));
        }
    }
}
