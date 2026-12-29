namespace AppEngine.Security.Tests;

internal static class TestApp
{
    // Utente e indirizzo simulati da header: TestServer non ha autenticazione né connessione reale
    public static async Task<WebApplication> StartAsync(Action<IServiceCollection> services, Action<WebApplication> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        services(builder.Services);

        var app = builder.Build();
        app.Use((context, next) =>
        {
            if (context.Request.Headers.TryGetValue("Test-User", out var user))
            {
                context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", user.ToString())], "Test"));
            }

            if (context.Request.Headers.TryGetValue("Test-Address", out var address))
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(address.ToString());
            }

            return next(context);
        });
        configure(app);

        await app.StartAsync();

        return app;
    }

    public static Task<HttpResponseMessage> SendAsync(this HttpClient client, string path, string? user = null,
        string? address = null, string? forwardedFor = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (user is not null)
        {
            request.Headers.Add("Test-User", user);
        }

        if (address is not null)
        {
            request.Headers.Add("Test-Address", address);
        }

        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        return client.SendAsync(request);
    }
}
