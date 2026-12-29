namespace AppEngine.Permissions.Tests;

public sealed class PermissionEndpointTests : IAsyncLifetime
{
    private const string Read = "orders.read";
    private const string Delete = "orders.delete";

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
        builder.Services.AddAuthorizationBuilder().AddPolicy("named", policy => policy.RequireClaim("sub", "bruno"));
        builder.Services.AddControllers().AddApplicationPart(typeof(OrdersController).Assembly);

        app = builder.Build();
        app.MapControllers();
        app.MapGet("/read", () => "ok").RequirePermission(Read);
        app.MapGet("/both", () => "ok").RequirePermission(Read).RequirePermission(Delete);
        app.MapGet("/named", () => "ok").RequireAuthorization("named").RequirePermission(Read);
        app.MapGet("/open", () => "ok").RequirePermission(Read).AllowAnonymous();
        app.MapGroup("/group").RequirePermission(Delete).MapGet("/item", () => "ok");

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppContextDb>();
            await context.Database.EnsureCreatedAsync();
            context.AddRange(new PermissionDefinition { Code = Read }, new PermissionDefinition { Code = Delete });
            context.AddRange(
                new RoleAssignment { RoleName = "reader", PermissionCode = Read },
                new RoleAssignment { RoleName = "cleaner", PermissionCode = Delete },
                new UserAssignment { UserId = "carla", PermissionCode = Read, IsGranted = false });
            await context.SaveChangesAsync();
        }

        await app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await app.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Theory]
    [InlineData("/read")]
    [InlineData("/group/item")]
    [InlineData("/controller/read")]
    public async Task An_anonymous_request_is_not_authenticated(string path)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync(path, null));
    }

    [Theory]
    [InlineData("/read", "anna", "reader", HttpStatusCode.OK)]
    [InlineData("/read", "anna", "cleaner", HttpStatusCode.Forbidden)]
    [InlineData("/read", "anna", "", HttpStatusCode.Forbidden)]
    [InlineData("/read", "carla", "reader", HttpStatusCode.Forbidden)]
    [InlineData("/group/item", "anna", "cleaner", HttpStatusCode.OK)]
    [InlineData("/group/item", "anna", "reader", HttpStatusCode.Forbidden)]
    [InlineData("/both", "anna", "reader", HttpStatusCode.Forbidden)]
    [InlineData("/both", "anna", "reader,cleaner", HttpStatusCode.OK)]
    [InlineData("/named", "anna", "reader", HttpStatusCode.Forbidden)]
    [InlineData("/named", "bruno", "reader", HttpStatusCode.OK)]
    [InlineData("/named", "bruno", "", HttpStatusCode.Forbidden)]
    [InlineData("/controller/read", "anna", "reader", HttpStatusCode.OK)]
    [InlineData("/controller/read", "anna", "cleaner", HttpStatusCode.Forbidden)]
    [InlineData("/controller/delete", "anna", "reader", HttpStatusCode.Forbidden)]
    [InlineData("/controller/delete", "anna", "cleaner", HttpStatusCode.Forbidden)]
    [InlineData("/controller/delete", "anna", "reader,cleaner", HttpStatusCode.OK)]
    public async Task The_permission_decides_the_access(string path, string user, string roles, HttpStatusCode expected)
    {
        Assert.Equal(expected, await GetAsync(path, $"{user}:{roles}"));
    }

    [Fact]
    public async Task Allow_anonymous_opens_the_endpoint()
    {
        Assert.Equal(HttpStatusCode.OK, await GetAsync("/open", null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void A_missing_code_is_rejected_at_startup(string? code)
    {
        Assert.ThrowsAny<ArgumentException>(() => new RequirePermissionAttribute(code!));
    }

    private async Task<HttpStatusCode> GetAsync(string path, string? user)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);

        if (user is not null)
        {
            request.Headers.Add(HeaderAuthentication.Header, user);
        }

        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private sealed class AppContextDb(DbContextOptions<AppContextDb> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }
}

[ApiController]
[Route("controller")]
[RequirePermission("orders.read")]
public sealed class OrdersController : ControllerBase
{
    [HttpGet("read")]
    public string Read() => "ok";

    [HttpGet("delete")]
    [RequirePermission("orders.delete")]
    public string Delete() => "ok";
}
