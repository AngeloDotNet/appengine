namespace AppEngine.Results.Tests;

public sealed class ActionResultExtensionsTests
{
    private sealed record Person(int Id, string Name);

    private static Exception Secret() => new InvalidOperationException("Password=hunter2", new TimeoutException("inner-secret"));

    private static async Task<WebApplication> StartAsync(Func<HttpContext, IActionResult> action, Action<IMvcBuilder>? mvc = null,
        Action<IServiceCollection>? services = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(action);
        var controllers = builder.Services.AddControllers().AddApplicationPart(typeof(ActionResultExtensionsTests).Assembly);
        mvc?.Invoke(controllers);
        services?.Invoke(builder.Services);

        var app = builder.Build();
        app.MapControllers();
        app.MapGet("/people/{id}", () => "person").WithName("person");
        await app.StartAsync();

        return app;
    }

    private static async Task<(HttpResponseMessage Response, string Body)> GetAsync(Func<HttpContext, IActionResult> action,
        Action<IMvcBuilder>? mvc = null, Action<IServiceCollection>? services = null, string? accept = null)
    {
        await using var app = await StartAsync(action, mvc, services);
        using var client = app.GetTestClient();

        if (accept is not null)
        {
            client.DefaultRequestHeaders.Accept.ParseAdd(accept);
        }

        var response = await client.GetAsync("/action");

        return (response, await response.Content.ReadAsStringAsync());
    }

    // Il traceId cambia a ogni richiesta: si confronta tutto il resto
    private static string WithoutTraceId(string body)
    {
        var json = JsonNode.Parse(body)!.AsObject();
        Assert.True(json.Remove("traceId"));

        return string.Join(",", json.OrderBy(property => property.Key, StringComparer.Ordinal)
            .Select(property => $"{property.Key}={property.Value!.ToJsonString()}"));
    }

    public static TheoryData<FailureReason> Reasons => [.. Enum.GetValues<FailureReason>().Where(reason => reason != FailureReason.None)];

    [Theory]
    [MemberData(nameof(Reasons))]
    public async Task Failure_IsTheSameOfMinimalApis(FailureReason reason)
    {
        await AssertSameAsync(Result.Fail(reason, errorDetail: "some detail"));
    }

    [Theory]
    [InlineData(ErrorResponseFormat.Default)]
    [InlineData(ErrorResponseFormat.List)]
    public async Task ValidationFailure_IsTheSameOfMinimalApis(ErrorResponseFormat format)
    {
        await AssertSameAsync(Result.Invalid([new("Name", "A"), new("Name", "B"), new("name", "C")]), format);
    }

    private static async Task AssertSameAsync(Result result, ErrorResponseFormat format = ErrorResponseFormat.Default)
    {
        await using var app = await StartAsync(context => result.ToActionResult(context),
            services: services => services.AddApiResults(options => options.ErrorResponseFormat = format));
        app.MapGet("/minimal", (HttpContext context) => result.ToApiResponse(context));
        using var client = app.GetTestClient();

        using var minimal = await client.GetAsync("/minimal");
        using var action = await client.GetAsync("/action");

        Assert.Equal(minimal.StatusCode, action.StatusCode);
        Assert.Equal("application/problem+json", action.Content.Headers.ContentType!.MediaType);
        Assert.Equal(
            WithoutTraceId(await minimal.Content.ReadAsStringAsync()).Replace("/minimal", "/action", StringComparison.Ordinal),
            WithoutTraceId(await action.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task FailureFromException_DoesNotExposeItsMessages()
    {
        var (response, body) = await GetAsync(context => Result<Person>.Fail(FailureReason.Generic, Secret()).ToActionResult(context));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("hunter2", body, StringComparison.Ordinal);
        Assert.DoesNotContain("inner-secret", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, ErrorResponseFormat.Default)]
    [InlineData(true, ErrorResponseFormat.Default)]
    [InlineData(false, ErrorResponseFormat.List)]
    [InlineData(true, ErrorResponseFormat.List)]
    public async Task ValidationFailure_WithXmlFormatters_DoesNotFail(bool dataContract, ErrorResponseFormat format)
    {
        var (response, body) = await GetAsync(context => Result.Invalid([new("Name", "ERROR_A")]).ToActionResult(context),
            mvc => _ = dataContract ? mvc.AddXmlDataContractSerializerFormatters() : mvc.AddXmlSerializerFormatters(),
            services => services.AddApiResults(options => options.ErrorResponseFormat = format),
            "application/xml");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("ERROR_A", body, StringComparison.Ordinal);
        // L'elenco degli errori esce solo in JSON
        Assert.Equal(format == ErrorResponseFormat.List ? "application/problem+json" : "application/problem+xml",
            response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task ProblemDetailsCustomization_IsApplied()
    {
        var (_, body) = await GetAsync(context => Result.Fail(FailureReason.NotFound).ToActionResult(context),
            services: services => services.AddProblemDetails(options => options.CustomizeProblemDetails =
                context => context.ProblemDetails.Extensions["node"] = "one"));

        Assert.Contains("\"node\":\"one\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Success_UsesTheJsonOptionsOfMvc()
    {
        var (response, body) = await GetAsync(context => Result<Person>.Ok(new Person(1, "Mario")).ToActionResult(context, 202),
            mvc => mvc.AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Contains("\"Name\":\"Mario\"", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, 204)]
    [InlineData(202, 202)]
    public async Task Success_WithoutContent_HasNoBody(int? requested, int expected)
    {
        var (response, body) = await GetAsync(context => Result.Ok().ToActionResult(context, requested));
        var (generic, genericBody) = await GetAsync(context => ((Result<Person>)Result.Ok()).ToActionResult(context, requested));

        Assert.Equal(expected, (int)response.StatusCode);
        Assert.Equal(expected, (int)generic.StatusCode);
        Assert.Empty(body + genericBody);
    }

    [Fact]
    public async Task Success_WithoutContentOfAValueType_HasNoBody()
    {
        var (converted, convertedBody) = await GetAsync(context => ((Result<int>)Result.Ok()).ToActionResult(context));

        Assert.Equal(HttpStatusCode.NoContent, converted.StatusCode);
        Assert.Empty(convertedBody);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Success_WithRouteName_Returns201WithLocation(bool generic)
    {
        var (response, body) = await GetAsync(context => generic
            ? Result<Person>.Ok(new Person(5, "Mario")).ToActionResult(context, "person", new { id = 5 })
            : Result.Ok().ToActionResult(context, "person", new { id = 5 }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/people/5", response.Headers.Location!.AbsolutePath);
        Assert.Equal(generic, body.Contains("Mario", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Success_WithFileContent_ReturnsTheFile(bool stream)
    {
        var (response, body) = await GetAsync(context => stream
            ? Result<StreamFileContent>.Ok(new(new MemoryStream("AB"u8.ToArray()), "text/plain", "a.txt")).ToActionResult(context)
            : Result<ByteArrayFileContent>.Ok(new("AB"u8.ToArray(), "text/plain", "a.txt")).ToActionResult(context));

        Assert.Equal("AB", body);
        Assert.Equal("text/plain", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("a.txt", response.Content.Headers.ContentDisposition!.FileName);
    }
}

/// <summary>Controller di prova: l'azione da eseguire arriva dal test.</summary>
public sealed class ActionController(Func<HttpContext, IActionResult> action) : ControllerBase
{
    [HttpGet("/action")]
    public IActionResult Get() => action(HttpContext);
}
