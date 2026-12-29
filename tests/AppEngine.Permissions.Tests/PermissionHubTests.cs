namespace AppEngine.Permissions.Tests;

// Il client parla il protocollo di SignalR a mano (long polling), così non serve un pacchetto in più
public sealed class PermissionHubTests : IAsyncLifetime
{
    private const char Separator = '\u001e';

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private WebApplication app = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Caching:Permissions:CacheKeyPrefix"] = "permissions:",
            ["Caching:Permissions:DefaultEntryOptions:Duration"] = "00:05:00"
        });
        builder.Services.AddDbContext<AppContextDb>(options => options.UseSqlite(connection));
        builder.Services.AddEnginePermissions<AppContextDb>(builder.Configuration);
        builder.Services.AddAuthentication(HeaderAuthentication.Scheme)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthentication>(HeaderAuthentication.Scheme, null);
        // Le opzioni di un singolo hub copiano i filtri globali: il controllo deve restare
        builder.Services.AddSignalR().AddHubOptions<OrdersHub>(options => options.EnableDetailedErrors = false);

        app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHub<OrdersHub>("/orders");
        await app.StartAsync();

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppContextDb>().Database.EnsureCreatedAsync();
        var admin = scope.ServiceProvider.GetRequiredService<IPermissionAdminService>();
        await admin.CreatePermissionAsync("orders.delete");
        await admin.GrantToRoleAsync("managers", "orders.delete");
    }

    public async Task DisposeAsync()
    {
        await app.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Theory]
    [InlineData(nameof(OrdersHub.Delete), 1)]
    [InlineData(nameof(OrdersHub.DeleteMany), 4)]
    public async Task A_protected_method_is_refused_without_the_permission(string method, int invocationType)
    {
        var answer = await InvokeAsync("anna:sales", method, invocationType);

        Assert.Contains(PermissionErrorKeys.Denied, answer, StringComparison.Ordinal);
        Assert.DoesNotContain("EXECUTED", answer, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(nameof(OrdersHub.Delete), 1)]
    [InlineData(nameof(OrdersHub.DeleteMany), 4)]
    public async Task A_protected_method_runs_with_the_permission(string method, int invocationType)
        => Assert.Contains("EXECUTED", await InvokeAsync("marco:managers", method, invocationType), StringComparison.Ordinal);

    [Fact]
    public async Task A_method_without_attribute_is_not_checked()
        => Assert.Contains("EXECUTED", await InvokeAsync("anna:sales", nameof(OrdersHub.Read), 1), StringComparison.Ordinal);

    private async Task<string> InvokeAsync(string user, string method, int invocationType)
    {
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(HeaderAuthentication.Header, user);

        using var negotiate = await client.PostAsync("/orders/negotiate?negotiateVersion=1", null);
        using var body = JsonDocument.Parse(await negotiate.Content.ReadAsStringAsync());
        var url = "/orders?id=" + body.RootElement.GetProperty("connectionToken").GetString();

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

    public sealed class OrdersHub : Hub
    {
        [RequirePermission("orders.delete")]
        public string Delete() => "EXECUTED";

        [RequirePermission("orders.delete")]
        public async IAsyncEnumerable<string> DeleteMany()
        {
            await Task.Yield();
            yield return "EXECUTED";
        }

        public string Read() => "EXECUTED";
    }

    private sealed class AppContextDb(DbContextOptions<AppContextDb> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}
