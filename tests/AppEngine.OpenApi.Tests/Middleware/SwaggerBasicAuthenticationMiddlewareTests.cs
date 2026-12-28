namespace AppEngine.OpenApi.Tests.Middleware;

/// <summary>
/// Test del middleware di autenticazione Basic di Swagger: percorsi protetti, credenziali valide e non valide, header malformati.
/// </summary>
public class SwaggerBasicAuthenticationMiddlewareTests
{
    private const string UserName = "admin";
    private const string Password = "s3cret:with:colons";

    private static (SwaggerBasicAuthenticationMiddleware Middleware, Func<bool> NextCalled) Create(
        string? userName = UserName, string? password = Password)
    {
        var nextCalled = false;
        var middleware = new SwaggerBasicAuthenticationMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Microsoft.Extensions.Options.Options.Create(new SwaggerSettings { UserName = userName, Password = password }));
        return (middleware, () => nextCalled);
    }

    private static DefaultHttpContext CreateContext(string path, string? authorization = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        if (authorization is not null)
        {
            context.Request.Headers.Authorization = authorization;
        }

        return context;
    }

    private static string Basic(string userName, string password) =>
        "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{userName}:{password}"));

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/swaggerx")]
    [InlineData("/")]
    public async Task Path_NotProtected_CallsNextWithoutCredentials(string path)
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext(path);

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled());
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/index.html")]
    [InlineData("/swagger")]
    [InlineData("/swagger/v1/swagger.json")]
    [InlineData("//index.html")]
    [InlineData("///index.html")]
    [InlineData("//swagger/index.html")]
    public async Task Path_Protected_WithoutHeader_Returns401WithChallenge(string path)
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext(path);

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Equal("Basic", context.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    public async Task Path_Protected_ValidCredentials_CallsNext()
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext("/swagger", Basic(UserName, Password));

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled());
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("wrong", "s3cret:with:colons")]
    [InlineData("ADMIN", "s3cret:with:colons")]
    [InlineData("", "")]
    [InlineData("admin", "s3cret:with:colons ")]
    public async Task Path_Protected_WrongCredentials_Returns401(string userName, string password)
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext("/swagger", Basic(userName, password));

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task Path_Protected_NonBasicScheme_Returns401()
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext("/swagger", "Bearer abc.def.ghi");

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task Path_Protected_CredentialsWithoutColon_Returns401()
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext("/swagger", "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("adminonly")));

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("admin", null)]
    [InlineData(null, "secret")]
    [InlineData("", "")]
    public async Task Settings_WithoutCompleteCredentials_DoNotProtectPaths(string? userName, string? password)
    {
        var (middleware, nextCalled) = Create(userName, password);
        var context = CreateContext("/swagger");

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled());
    }

    [Theory]
    [InlineData("Basic !!!not-base64!!!")]
    [InlineData("Basic ")]
    [InlineData("Basic")]
    [InlineData("Basic a b")]
    [InlineData("Basic abc")]
    [InlineData("Basic \u0001")]
    public async Task MalformedAuthorization_Returns401_NeverThrows(string authorization)
    {
        // Piano, Fase 6 punto 5: un header malformato produce 401, non un'eccezione (500).
        var (middleware, nextCalled) = Create();
        var context = CreateContext("/swagger", authorization);

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task NonAsciiCredentials_WithMatchingValues_CallsNext()
    {
        var (middleware, nextCalled) = Create("amministratore-è", "pässwörd");
        var context = CreateContext("/swagger", Basic("amministratore-è", "pässwörd"));

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled());
    }

    [Fact]
    public async Task EmptyCredentialsAgainstConfigured_Returns401()
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext("/swagger", "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(":")));

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/SWAGGER")]
    [InlineData("/Swagger/v1/swagger.json")]
    [InlineData("/Index.HTML")]
    [InlineData("/swagger/../admin")]
    public async Task Path_CaseVariationOrTraversal_DoesNotBypassAuthentication(string path)
    {
        var (middleware, nextCalled) = Create();
        var context = CreateContext(path);

        await middleware.InvokeAsync(context);

        // Path matching is case-insensitive; a path still starting with the /swagger segment stays protected.
        Assert.False(nextCalled());
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Theory]
    [InlineData(null, "secret")]
    [InlineData("admin", "  ")]
    public void Settings_RequireAuthenticationWithoutCompleteCredentials_Throws(string? userName, string? password)
    {
        var settings = Microsoft.Extensions.Options.Options.Create(new SwaggerSettings { RequireAuthentication = true, UserName = userName, Password = password });

        Assert.Throws<InvalidOperationException>(() => new SwaggerBasicAuthenticationMiddleware(_ => Task.CompletedTask, settings));
    }
}
