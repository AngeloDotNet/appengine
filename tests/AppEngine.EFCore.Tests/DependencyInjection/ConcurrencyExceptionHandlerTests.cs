namespace AppEngine.EFCore.Tests.DependencyInjection;

public class ConcurrencyExceptionHandlerTests
{
    [Theory]
    [InlineData("/conflict", HttpStatusCode.Conflict)]
    [InlineData("/other", HttpStatusCode.InternalServerError)]
    public async Task OnlyConcurrencyConflicts_BecomeA409(string url, HttpStatusCode expected)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();
        builder.Services.AddConcurrencyExceptionHandler();
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/conflict", string () => throw new DbUpdateConcurrencyException("internal detail"));
        app.MapGet("/other", string () => throw new InvalidOperationException("internal detail"));
        await app.StartAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("internal detail", body);
        Assert.Equal(expected == HttpStatusCode.Conflict, body.Contains("ERROR_CONCURRENCY_CONFLICT", StringComparison.Ordinal));
    }
}
