namespace AppEngine.Auth.Keycloak.Tests;

public sealed class KeycloakAuthenticationTests : IAsyncLifetime
{
    private const string Issuer = "https://sso.test/realms/orders";
    private const string Audience = "orders-api";

    private readonly RSA rsa = RSA.Create(2048);
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        app = Build(new() { ["Keycloak:Authority"] = Issuer, ["Keycloak:Audience"] = Audience });
        await app.StartAsync();
        client = app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        await app.DisposeAsync();
        rsa.Dispose();
    }

    private WebApplication Build(Dictionary<string, string?> settings, Action<IServiceCollection>? configure = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddKeycloakAuthentication(builder.Configuration);

        // Il realm è simulato: la configurazione OpenID e la chiave pubblica sono già note
        var realm = new OpenIdConnectConfiguration { Issuer = Issuer };
        realm.SigningKeys.Add(new RsaSecurityKey(rsa.ExportParameters(false)));
        builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Configuration = realm);
        configure?.Invoke(builder.Services);

        var application = builder.Build();
        application.UseAuthentication();
        application.UseAuthorization();
        application.MapGet("/me", (ClaimsPrincipal user) => new Me(user.Identity!.Name, user.FindFirstValue("sub"),
            [.. user.FindAll(ClaimTypes.Role).Select(claim => claim.Value)])).RequireAuthorization();
        application.MapGet("/admin", () => Results.Ok()).RequireAuthorization(policy => policy.RequireRole("admin"));

        return application;
    }

    private static Dictionary<string, object> Claims(string type = "Bearer") => new()
    {
        ["sub"] = "42",
        ["preferred_username"] = "anna",
        ["typ"] = type
    };

    private static Dictionary<string, object> Roles(params string[] roles) => new() { ["roles"] = roles };

    private string Token(Dictionary<string, object> claims, string issuer = Issuer, string audience = Audience,
        DateTime? expires = null, SigningCredentials? credentials = null)
        => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = DateTime.UtcNow.AddHours(-2),
            NotBefore = DateTime.UtcNow.AddHours(-2),
            Expires = expires ?? DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = credentials ?? new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256)
        });

    private async Task<HttpResponseMessage> GetAsync(string url, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Realm_roles_and_roles_of_the_client_become_roles_of_the_user()
    {
        var claims = Claims();
        claims["realm_access"] = Roles("user");
        claims["resource_access"] = new Dictionary<string, object>
        {
            [Audience] = Roles("admin", "user"),
            ["other-client"] = Roles("owner")
        };

        var me = await (await GetAsync("/me", Token(claims))).Content.ReadFromJsonAsync<Me>();

        Assert.Equal("anna", me!.Name);
        Assert.Equal("42", me.Id);
        Assert.Equal(["admin", "user"], me.Roles.Order());
    }

    [Fact]
    public async Task A_role_of_another_client_does_not_authorize()
    {
        var claims = Claims();
        claims["resource_access"] = new Dictionary<string, object> { ["other-client"] = Roles("admin") };

        var response = await GetAsync("/admin", Token(claims));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[\"admin\"]")]
    [InlineData("{\"roles\":\"admin\"}")]
    public async Task A_malformed_role_claim_gives_no_role(string value)
    {
        var claims = Claims();
        claims["realm_access"] = value;

        var response = await GetAsync("/admin", Token(claims));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("ID")]
    [InlineData("Refresh")]
    public async Task A_token_that_is_not_an_access_token_is_rejected(string type)
    {
        var response = await GetAsync("/me", Token(Claims(type)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Events_replaced_by_the_application_keep_the_checks_and_the_roles()
    {
        await using var other = Build(new() { ["Keycloak:Authority"] = Issuer, ["Keycloak:Audience"] = Audience },
            services => services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
                options => options.Events = new JwtBearerEvents { OnMessageReceived = _ => Task.CompletedTask }));
        await other.StartAsync();
        client = other.GetTestClient();
        var claims = Claims();
        claims["realm_access"] = Roles("admin");

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/me", Token(Claims("ID")))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/admin", Token(claims))).StatusCode);
    }

    [Fact]
    public async Task Wrong_issuer_audience_expiration_or_signature_are_rejected()
    {
        using var other = RSA.Create(2048);
        // La chiave pubblica del realm usata come segreto HMAC
        var confused = new SigningCredentials(new SymmetricSecurityKey(rsa.ExportSubjectPublicKeyInfo()), SecurityAlgorithms.HmacSha256);
        string[] tokens =
        [
            Token(Claims(), issuer: "https://sso.test/realms/other"),
            Token(Claims(), audience: "another-api"),
            Token(Claims(), expires: DateTime.UtcNow.AddMinutes(-5)),
            Token(Claims(), credentials: new SigningCredentials(new RsaSecurityKey(other), SecurityAlgorithms.RsaSha256)),
            Token(Claims(), credentials: confused),
            "not-a-token"
        ];

        foreach (var token in tokens)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/me", token)).StatusCode);
        }
    }

    [Theory]
    [InlineData(null, Audience)]
    [InlineData("realms/orders", Audience)]
    [InlineData("http://sso.test/realms/orders", Audience)]
    [InlineData(Issuer, "")]
    public async Task Invalid_settings_stop_the_startup(string? authority, string audience)
    {
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await using var invalid = Build(new() { ["Keycloak:Authority"] = authority, ["Keycloak:Audience"] = audience });
            await invalid.StartAsync();
        });
    }

    private sealed record Me(string? Name, string? Id, string[] Roles);
}
