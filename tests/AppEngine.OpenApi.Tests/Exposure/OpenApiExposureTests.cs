namespace AppEngine.OpenApi.Tests.Exposure;

public class OpenApiExposureTests
{
    private const string DocumentPattern = "/openapi/{documentName}.json";

    [Fact]
    public void Resolve_MissingValue_ReturnsDevelopment() =>
        Assert.Equal(OpenApiExposure.Development, OpenApiExposureResolver.Resolve(CreateConfiguration(null)));

    [Fact]
    public void Resolve_EmptyValue_ReturnsDevelopment() =>
        Assert.Equal(OpenApiExposure.Development, OpenApiExposureResolver.Resolve(CreateConfiguration("   ")));

    [Theory]
    [InlineData("none", OpenApiExposure.None)]
    [InlineData("Development", OpenApiExposure.Development)]
    [InlineData("AUTHENTICATED", OpenApiExposure.Authenticated)]
    [InlineData(" Authenticated ", OpenApiExposure.Authenticated)]
    public void Resolve_KnownValue_IsReadIgnoringCaseAndSpaces(string value, OpenApiExposure expected) =>
        Assert.Equal(expected, OpenApiExposureResolver.Resolve(CreateConfiguration(value)));

    [Theory]
    [InlineData("public")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("Production")]
    public void Resolve_UnknownValue_Throws(string value) =>
        Assert.Throws<InvalidOperationException>(() => OpenApiExposureResolver.Resolve(CreateConfiguration(value)));

    [Theory]
    [InlineData(OpenApiExposure.None, "Development", false)]
    [InlineData(OpenApiExposure.None, "Production", false)]
    [InlineData(OpenApiExposure.Development, "Development", true)]
    [InlineData(OpenApiExposure.Development, "Production", false)]
    [InlineData(OpenApiExposure.Authenticated, "Development", true)]
    [InlineData(OpenApiExposure.Authenticated, "Production", true)]
    public void IsDocumentExposed_FollowsExposureAndEnvironment(OpenApiExposure exposure, string environmentName, bool expected) =>
        Assert.Equal(expected, OpenApiExposureResolver.IsDocumentExposed(exposure, CreateEnvironment(environmentName)));

    [Fact]
    public async Task MapOpenApiExposure_None_DoesNotExposeDocument()
    {
        await using var app = BuildApp("Development", "None");
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MapOpenApiExposure_DevelopmentInDevelopment_ExposesDocument()
    {
        await using var app = BuildApp("Development", "Development");
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MapOpenApiExposure_DevelopmentInProduction_DoesNotExposeDocument()
    {
        await using var app = BuildApp("Production", "Development");
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MapOpenApiExposure_Authenticated_RequiresAuthorizationOnDocument()
    {
        await using var app = BuildApp("Production", "Authenticated");
        await app.StartAsync();

        // Il documento è mappato in produzione e porta i metadati di autorizzazione (nessuna richiesta HTTP: non c'è uno schema di autenticazione nel test).
        var documentEndpoint = RouteEndpoints(app).Single(endpoint => endpoint.RoutePattern.RawText == DocumentPattern);

        Assert.NotNull(documentEndpoint.Metadata.GetMetadata<IAuthorizeData>());
    }

    [Fact]
    public async Task MapOpenApiExposure_None_DoesNotMapAnyDocumentEndpoint()
    {
        await using var app = BuildApp("Production", "None");
        await app.StartAsync();

        // L'endpoint di controllo verifica che la lista degli endpoint sia già popolata: senza, l'assenza del documento non dimostrerebbe nulla.
        var patterns = RouteEndpoints(app).Select(endpoint => endpoint.RoutePattern.RawText).ToList();

        Assert.Contains("/ping", patterns);
        Assert.DoesNotContain(DocumentPattern, patterns);
    }

    [Fact]
    public async Task AddVersioningApi_AppliesTheCustomizationsToTheListedVersion()
    {
        await using var app = BuildApp("Development", "Development");
        await app.StartAsync();

        using var client = app.GetTestClient();
        var document = await client.GetStringAsync("/openapi/v1.json");

        // La risposta di errore predefinita è tra le personalizzazioni attive per impostazione predefinita.
        Assert.Contains("\"default\"", document);
        Assert.DoesNotContain("\"servers\"", document);
    }

    // Elenca gli endpoint registrati nell'applicazione avviata.
    private static IEnumerable<RouteEndpoint> RouteEndpoints(WebApplication app) =>
        app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

    [Theory]
    [InlineData("Production", "None", HttpStatusCode.NotFound)]
    [InlineData("Production", "Development", HttpStatusCode.NotFound)]
    [InlineData("Development", "Development", HttpStatusCode.OK)]
    [InlineData("Production", "Authenticated", HttpStatusCode.OK)]
    public async Task MapDocumentationTool_FollowsExposure_ForSwaggerUi(string environmentName, string exposure, HttpStatusCode expected)
    {
        var app = BuildApp(environmentName, exposure, mapSwaggerUi: true);
        await using var _ = app;
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync("/index.html");

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("/index.html")]
    [InlineData("/index.html/")]
    [InlineData("//index.html")]
    [InlineData("///index.html")]
    [InlineData("/INDEX.HTML")]
    public async Task MapDocumentationTool_CredentialsOnlyInArgument_ProtectsSwaggerUi(string path)
    {
        // Le credenziali arrivano solo al metodo, senza Configure<SwaggerSettings>: la pagina non deve restare aperta.
        var app = BuildApp("Development", "Development", mapSwaggerUi: true, swaggerSettings: ProtectedSettings());
        await using var _ = app;
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync(new Uri("http://localhost" + path));

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("s3cret", HttpStatusCode.OK)]
    [InlineData("wrong", HttpStatusCode.Unauthorized)]
    public async Task MapDocumentationTool_CredentialsOnlyInArgument_ChecksThem(string password, HttpStatusCode expected)
    {
        var app = BuildApp("Development", "Development", mapSwaggerUi: true, swaggerSettings: ProtectedSettings());
        await using var _ = app;
        await app.StartAsync();

        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"admin:{password}")));
        var response = await client.GetAsync("/index.html");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task MapDocumentationTool_CredentialsOnlyRegistered_ProtectsSwaggerUi()
    {
        var app = BuildApp("Development", "Development", mapSwaggerUi: true, swaggerSettings: new SwaggerSettings { RequireAuthentication = true },
            registeredSettings: settings =>
            {
                settings.UserName = "admin";
                settings.Password = "s3cret";
            });
        await using var _ = app;
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.GetAsync("/index.html");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("admin", "")]
    [InlineData("   ", "s3cret")]
    public async Task MapDocumentationTool_AuthenticationWithoutCredentials_ThrowsAtStartup(string? userName, string? password)
    {
        var settings = new SwaggerSettings { RequireAuthentication = true, UserName = userName, Password = password };

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await using var app = BuildApp("Development", "Development", mapSwaggerUi: true, swaggerSettings: settings);
            await app.StartAsync();
        });
    }

    [Fact]
    public async Task MapDocumentationTool_UiNotExposed_DoesNotRequireCredentials()
    {
        var app = BuildApp("Production", "Development", mapSwaggerUi: true, swaggerSettings: new SwaggerSettings { RequireAuthentication = true });
        await using var _ = app;

        await app.StartAsync();
    }

    [Theory]
    [InlineData("s3cret", HttpStatusCode.Unauthorized)]
    [InlineData("", null)]
    public async Task MapDocumentationTool_AuthenticationOnlyRegistered_IsEnforced(string password, HttpStatusCode? expected)
    {
        // Il flag è attivo solo nelle opzioni registrate: la UI va protetta comunque; senza password l'avvio si blocca.
        async Task<HttpStatusCode> GetPageAsync()
        {
            await using var app = BuildApp("Development", "Development", mapSwaggerUi: true, registeredSettings: settings =>
            {
                settings.RequireAuthentication = true;
                settings.UserName = "admin";
                settings.Password = password;
            });
            await app.StartAsync();

            using var client = app.GetTestClient();
            return (await client.GetAsync("/index.html")).StatusCode;
        }

        if (expected is null)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(GetPageAsync);
        }
        else
        {
            Assert.Equal(expected, await GetPageAsync());
        }
    }

    private static SwaggerSettings ProtectedSettings() => new() { RequireAuthentication = true, UserName = "admin", Password = "s3cret" };

    [Fact]
    public void MapOpenApiExposure_UnknownValue_ThrowsAtStartup()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { [OpenApiExposureResolver.ConfigurationKey] = "public" });
        builder.Services.AddOpenApi();
        using var app = builder.Build();

        Assert.Throws<InvalidOperationException>(() => app.MapOpenApiExposure());
    }

    // Crea un'applicazione di test con l'ambiente e il valore di esposizione indicati (null: chiave assente).
    // Con mapSwaggerUi mappa la UI di Swagger tramite MapDocumentationTool, altrimenti il documento.
    private static WebApplication BuildApp(string environmentName, string? exposure, bool mapSwaggerUi = false, SwaggerSettings? swaggerSettings = null,
        Action<SwaggerSettings>? registeredSettings = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environmentName });
        builder.WebHost.UseTestServer();

        var settings = new Dictionary<string, string?>();

        if (exposure is not null)
        {
            settings[OpenApiExposureResolver.ConfigurationKey] = exposure;
        }

        builder.Configuration.AddInMemoryCollection(settings);

        // Come nell'uso reale: documenti per versione registrati da AddVersioningApi.
        builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), [], null);

        if (registeredSettings is not null)
        {
            builder.Services.Configure(registeredSettings);
        }

        var app = builder.Build();

        // Un endpoint versionato fa comparire la versione "v1" nelle descrizioni dell'API.
        var versionSet = app.NewApiVersionSet().HasApiVersion(new ApiVersion(1, 0)).Build();
        app.MapGet("/ping", () => Results.Ok()).WithApiVersionSet(versionSet).MapToApiVersion(new ApiVersion(1, 0));

        if (mapSwaggerUi)
        {
            ServiceCollectionExtensions.MapDocumentationTool(new AppSettings(), ApiDocumentationTool.SwaggerUI, swaggerSettings ?? new SwaggerSettings(), new ScalarSettings(), app);
        }
        else
        {
            app.MapOpenApiExposure();
        }

        return app;
    }

    private static IConfiguration CreateConfiguration(string? value)
    {
        var settings = new Dictionary<string, string?>();

        if (value is not null)
        {
            settings[OpenApiExposureResolver.ConfigurationKey] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
    }

    // Ricava l'ambiente di hosting dal nome, senza avviare l'applicazione.
    private static IWebHostEnvironment CreateEnvironment(string environmentName) =>
        WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environmentName }).Environment;
}
