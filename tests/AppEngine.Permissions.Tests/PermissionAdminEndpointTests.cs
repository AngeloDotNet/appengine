namespace AppEngine.Permissions.Tests;

public sealed class PermissionAdminEndpointTests : IAsyncLifetime
{
    private const string Manage = "permissions.manage";
    private const string Read = "orders.read";
    private const string Prefix = "/api/v1/permissions";
    private const string Admin = "root:admin";
    private const string TenantAdmin = "tina:admin:a";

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

        app = builder.Build();
        app.MapPermissionAdminEndpoints(Prefix, Manage);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppContextDb>().Database.EnsureCreatedAsync();
            var admin = scope.ServiceProvider.GetRequiredService<IPermissionAdminService>();
            await admin.CreatePermissionAsync(Manage);
            await admin.CreatePermissionAsync(Read);
            await admin.GrantToRoleAsync("admin", Manage);
        }

        await app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await app.DisposeAsync();
        await connection.DisposeAsync();
    }

    public static TheoryData<string, string, object?> Routes => new()
    {
        { "GET", "/definitions", null },
        { "POST", "/definitions", new { code = "x" } },
        { "PUT", $"/definitions/{Read}", new { description = "x" } },
        { "DELETE", $"/definitions/{Read}", null },
        { "GET", "/roles?roleName=sales", null },
        { "PUT", "/roles", new { roleName = "intruder", permissionCode = Manage } },
        { "DELETE", $"/roles?roleName=admin&permissionCode={Manage}", null },
        { "GET", "/users?userId=anna", null },
        { "PUT", "/users", new { userId = "intruder", permissionCode = Manage, isGranted = true } },
        { "DELETE", $"/users?userId=anna&permissionCode={Read}", null }
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Every_endpoint_requires_authentication_and_the_permission(string method, string path, object? body)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(method, path, null, body)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(method, path, "mallory:sales", body)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(method, path, "mallory:sales:a", body)).Status);
    }

    [Fact]
    public async Task A_global_administrator_manages_everything()
    {
        await ExpectAsync(HttpStatusCode.Created, "POST", "/definitions", Admin, new { code = "reports.read", description = "Reports" });
        await ExpectAsync(HttpStatusCode.Conflict, "POST", "/definitions", Admin, new { code = "reports.read" });
        await ExpectAsync(HttpStatusCode.NoContent, "PUT", "/definitions/reports.read", Admin, new { description = "All" });
        Assert.Contains("\"totalCount\":3", (await SendAsync("GET", "/definitions", Admin)).Body);

        await ExpectAsync(HttpStatusCode.NoContent, "PUT", "/roles", Admin, new { roleName = "sales/eu", permissionCode = Read });
        Assert.Contains(Read, (await SendAsync("GET", "/roles?roleName=sales%2Feu", Admin)).Body);
        await ExpectAsync(HttpStatusCode.NoContent, "DELETE", $"/roles?roleName=sales%2Feu&permissionCode={Read}", Admin);
        await ExpectAsync(HttpStatusCode.NotFound, "DELETE", $"/roles?roleName=sales%2Feu&permissionCode={Read}", Admin);

        await ExpectAsync(HttpStatusCode.NoContent, "PUT", "/users", Admin, new { userId = "anna", permissionCode = Read, isGranted = false });
        Assert.Contains("\"isGranted\":false", (await SendAsync("GET", "/users?userId=anna", Admin)).Body);
        await ExpectAsync(HttpStatusCode.NoContent, "DELETE", $"/users?userId=anna&permissionCode={Read}", Admin);

        await ExpectAsync(HttpStatusCode.NoContent, "DELETE", "/definitions/reports.read", Admin);
        await ExpectAsync(HttpStatusCode.NotFound, "DELETE", "/definitions/reports.read", Admin);
    }

    [Fact]
    public async Task A_revocation_through_the_endpoints_is_effective_at_once()
    {
        await ExpectAsync(HttpStatusCode.OK, "GET", "/definitions", Admin);
        await ExpectAsync(HttpStatusCode.NoContent, "DELETE", $"/roles?roleName=admin&permissionCode={Manage}", Admin);
        await ExpectAsync(HttpStatusCode.Forbidden, "GET", "/definitions", Admin);
    }

    [Fact]
    public async Task The_required_permission_cannot_be_deleted()
    {
        var (status, body) = await SendAsync("DELETE", $"/definitions/{Manage}", Admin);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Contains(PermissionErrorKeys.Protected, body);
    }

    [Fact]
    public async Task A_tenant_administrator_cannot_change_the_permissions()
    {
        await ExpectAsync(HttpStatusCode.OK, "GET", "/definitions", TenantAdmin);
        await ExpectAsync(HttpStatusCode.Forbidden, "POST", "/definitions", TenantAdmin, new { code = "x" });
        await ExpectAsync(HttpStatusCode.Forbidden, "PUT", $"/definitions/{Read}", TenantAdmin, new { description = "x" });
        await ExpectAsync(HttpStatusCode.Forbidden, "DELETE", $"/definitions/{Read}", TenantAdmin);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("b")]
    [InlineData("A")]
    [InlineData("")]
    public async Task A_tenant_administrator_cannot_change_another_tenant(string? tenantId)
    {
        var query = tenantId is null ? "" : $"&tenantId={tenantId}";

        await ExpectAsync(HttpStatusCode.Forbidden, "PUT", "/roles", TenantAdmin,
            new { roleName = "admin", permissionCode = Read, tenantId });
        await ExpectAsync(HttpStatusCode.Forbidden, "PUT", "/users", TenantAdmin,
            new { userId = "tina", permissionCode = Read, tenantId, isGranted = true });
        await ExpectAsync(HttpStatusCode.Forbidden, "DELETE", $"/roles?roleName=admin&permissionCode={Manage}{query}", TenantAdmin);
        await ExpectAsync(HttpStatusCode.Forbidden, "DELETE", $"/users?userId=tina&permissionCode={Read}{query}", TenantAdmin);
    }

    [Fact]
    public async Task A_tenant_administrator_sees_and_changes_only_the_own_tenant()
    {
        await ExpectAsync(HttpStatusCode.NoContent, "PUT", "/roles", Admin, new { roleName = "sales", permissionCode = Manage });
        await ExpectAsync(HttpStatusCode.NoContent, "PUT", "/roles", Admin, new { roleName = "sales", permissionCode = Read, tenantId = "b" });
        await ExpectAsync(HttpStatusCode.NoContent, "PUT", "/roles", TenantAdmin,
            new { roleName = "sales", permissionCode = Read, tenantId = "a" });

        var (_, body) = await SendAsync("GET", "/roles?roleName=sales", TenantAdmin);

        Assert.Contains("\"totalCount\":1", body);
        Assert.Contains("\"tenantId\":\"a\"", body);
        await ExpectAsync(HttpStatusCode.NoContent, "DELETE", $"/roles?roleName=sales&permissionCode={Read}&tenantId=a", TenantAdmin);
    }

    [Theory]
    [InlineData("POST", "/definitions", "{}", PermissionErrorKeys.Code)]
    [InlineData("POST", "/definitions", """{"code":"a';DROP TABLE Permissions;--"}""", PermissionErrorKeys.Code)]
    [InlineData("PUT", "/roles", "{}", PermissionErrorKeys.Role)]
    [InlineData("PUT", "/users", """{"userId":"anna","permissionCode":"orders.read"}""", PermissionErrorKeys.IsGranted)]
    [InlineData("PUT", "/users", """{"userId":"a\u0000","permissionCode":"orders.read","isGranted":true}""", PermissionErrorKeys.User)]
    [InlineData("GET", "/definitions?pageSize=1000000", null, PermissionErrorKeys.Paging)]
    [InlineData("GET", "/roles", null, PermissionErrorKeys.Role)]
    [InlineData("GET", "/users?userId=%0d%0a", null, PermissionErrorKeys.User)]
    [InlineData("DELETE", "/roles", null, PermissionErrorKeys.Role)]
    [InlineData("DELETE", "/definitions/%3Cscript%3E", null, PermissionErrorKeys.Code)]
    public async Task A_malicious_request_is_rejected_with_a_key(string method, string path, string? json, string key)
    {
        var (status, body) = await SendRawAsync(method, path, Admin, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Contains(key, body);
    }

    [Theory]
    [InlineData("POST", "/definitions", "{not json")]
    [InlineData("PUT", "/users", """{"isGranted":"yes"}""")]
    [InlineData("GET", "/definitions?pageSize=abc", null)]
    public async Task A_malformed_request_is_a_bad_request(string method, string path, string? json)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await SendRawAsync(method, path, Admin, json)).Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("permissions manage")]
    public void An_invalid_permission_is_rejected_at_startup(string code)
    {
        Assert.Throws<ArgumentException>(() => app.MapPermissionAdminEndpoints("/other", code));
    }

    private async Task ExpectAsync(HttpStatusCode expected, string method, string path, string user, object? body = null)
    {
        Assert.Equal(expected, (await SendAsync(method, path, user, body)).Status);
    }

    private Task<(HttpStatusCode Status, string Body)> SendAsync(string method, string path, string? user, object? body = null)
        => SendRawAsync(method, path, user, body is null ? null : JsonSerializer.Serialize(body));

    private async Task<(HttpStatusCode Status, string Body)> SendRawAsync(string method, string path, string? user, string? json)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), Prefix + path);

        if (user is not null)
        {
            request.Headers.Add(HeaderAuthentication.Header, user);
        }

        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private sealed class AppContextDb(DbContextOptions<AppContextDb> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}
