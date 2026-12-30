using Microsoft.AspNetCore.Hosting;

namespace AppEngine.Licensing.Tests;

/// <summary>
/// Test di RequireFeature sui metodi di un hub SignalR.
/// </summary>
/// <remarks>
/// Il client parla il protocollo di SignalR a mano (long polling), così non serve un pacchetto in più.
/// </remarks>
public sealed class HubTests : LicensingTestBase
{
    private const char Separator = '\u001e';

    private WebApplication app = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<TimeProvider>(Clock);
        builder.Services.AddDbContext<AppContextForTests>(UseDatabase);
        builder.Services.AddEngineLicensing<AppContextForTests>(builder.Configuration);
        builder.Services.AddAuthentication("header")
            .AddScheme<AuthenticationSchemeOptions, EndpointTests.HeaderAuthentication>("header", null);
        builder.Services.AddSignalR();
        app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHub<ExportHub>("/export");
        await app.StartAsync();
        await PlanAsync();
        await OrganizationAsync(1, "anna");
    }

    public override async Task DisposeAsync()
    {
        await app.DisposeAsync();
        await base.DisposeAsync();
    }

    [Theory]
    [InlineData(nameof(ExportHub.Export), 1)]
    [InlineData(nameof(ExportHub.ExportMany), 4)]
    public async Task A_protected_method_is_refused_without_the_feature(string method, int invocationType)
    {
        var answer = await InvokeAsync("bruno", method, invocationType);

        Assert.Contains("ERROR_FEATURE_NOT_INCLUDED", answer, StringComparison.Ordinal);
        Assert.DoesNotContain("EXECUTED", answer, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(nameof(ExportHub.Export), 1)]
    [InlineData(nameof(ExportHub.ExportMany), 4)]
    public async Task A_protected_method_runs_with_the_feature(string method, int invocationType)
        => Assert.Contains("EXECUTED", await InvokeAsync("anna", method, invocationType), StringComparison.Ordinal);

    [Fact]
    public async Task A_method_without_attribute_is_not_checked()
        => Assert.Contains("EXECUTED", await InvokeAsync("bruno", nameof(ExportHub.Read), 1), StringComparison.Ordinal);

    private async Task<string> InvokeAsync(string user, string method, int invocationType)
    {
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-User", user);

        using var negotiate = await client.PostAsync("/export/negotiate?negotiateVersion=1", null);
        using var body = JsonDocument.Parse(await negotiate.Content.ReadAsStringAsync());
        var url = "/export?id=" + body.RootElement.GetProperty("connectionToken").GetString();

        await client.GetStringAsync(url);
        await SendAsync(client, url, """{"protocol":"json","version":1}""");
        await client.GetStringAsync(url);
        await SendAsync(client, url, $$"""{"type":{{invocationType}},"invocationId":"1","target":"{{method}}","arguments":[]}""");

        var received = new StringBuilder();

        // Lo streaming risponde con più messaggi: si legge fino a quello di chiusura
        while (!received.ToString().Contains("\"type\":3", StringComparison.Ordinal))
        {
            received.Append(await client.GetStringAsync(url));
        }

        return received.ToString();
    }

    private static async Task SendAsync(HttpClient client, string url, string message)
    {
        using var content = new StringContent(message + Separator);
        using var response = await client.PostAsync(url, content);
        response.EnsureSuccessStatusCode();
    }

    public sealed class ExportHub : Hub
    {
        [RequireFeature("export")]
        public string Export() => "EXECUTED";

        [RequireFeature("export")]
        public async IAsyncEnumerable<string> ExportMany()
        {
            await Task.Yield();
            yield return "EXECUTED";
        }

        public string Read() => "EXECUTED";
    }
}
