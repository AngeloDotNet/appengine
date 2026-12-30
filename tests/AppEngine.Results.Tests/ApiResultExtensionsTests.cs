namespace AppEngine.Results.Tests;

public class ApiResultExtensionsTests
{
    private sealed record Person(int Id, string Name);

    private static Exception Secret() => new InvalidOperationException("Password=hunter2\r\nforged", new TimeoutException("inner-secret"));

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(Func<HttpContext, IResult> endpoint,
        Action<ApiResultOptions>? options = null, ILoggerProvider? logs = null)
    {
        using var host = new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureLogging(logging =>
                {
                    if (logs is not null)
                    {
                        logging.AddProvider(logs);
                    }
                })
                .ConfigureServices(services => services.AddApiResults(options))
                .Configure(app => app.Run(context => endpoint(context).ExecuteAsync(context))))
            .Build();
        await host.StartAsync();

        using var response = await host.GetTestClient().GetAsync("/people/1");

        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement.Clone();

    public static TheoryData<FailureReason, int, string> Mapping => new()
    {
        { FailureReason.BadRequest, 400, "ERROR_BAD_REQUEST" },
        { FailureReason.Unauthorized, 401, "ERROR_UNAUTHORIZED" },
        { FailureReason.Forbidden, 403, "ERROR_FORBIDDEN" },
        { FailureReason.NotFound, 404, "ERROR_NOT_FOUND" },
        { FailureReason.Conflict, 409, "ERROR_CONFLICT" },
        { FailureReason.NotAcceptable, 406, "ERROR_INVALID_REQUEST" },
        { FailureReason.Timeout, 408, "ERROR_TIMEOUT" },
        { FailureReason.InvalidFile, 415, "ERROR_INVALID_FILE" },
        { FailureReason.BusinessRule, 422, "ERROR_BUSINESS_RULE" },
        { FailureReason.Validation, 422, "ERROR_VALIDATION" },
        { FailureReason.Generic, 500, "ERROR_GENERIC" },
        { FailureReason.ServiceUnavailable, 503, "ERROR_SERVICE_UNAVAILABLE" }
    };

    [Theory]
    [MemberData(nameof(Mapping))]
    public async Task Failure_WithoutMessage_ReturnsStatusAndTranslationKey(FailureReason reason, int status, string key)
    {
        var (code, body) = await GetAsync(context => Result.Fail(reason).ToApiResponse(context));

        Assert.Equal(status, (int)code);
        Assert.Equal(key, Json(body).GetProperty("title").GetString());
        Assert.True(Json(body).TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Failure_WithApplicationKey_KeepsIt()
    {
        var (_, body) = await GetAsync(context => Result.Fail(FailureReason.Conflict, "ERROR_PERSON_ALREADY_EXISTS").ToApiResponse(context));

        Assert.Equal("ERROR_PERSON_ALREADY_EXISTS", Json(body).GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidationErrors_Return422WithErrors(bool generic)
    {
        var error = new ValidationError("Name", "ERROR_FIELD_REQUIRED");

        var (code, body) = await GetAsync(context => generic
            ? Result<Person>.Invalid([error]).ToApiResponse(context)
            : Result.Invalid([error]).ToApiResponse(context));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, code);
        Assert.Equal("ERROR_VALIDATION", Json(body).GetProperty("title").GetString());
        Assert.Equal("ERROR_FIELD_REQUIRED", Json(body).GetProperty("errors").GetProperty("Name")[0].GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailureFromException_DoesNotExposeItsMessages(bool generic)
    {
        var (code, body) = await GetAsync(context => generic
            ? Result<Person>.Fail(FailureReason.Generic, Secret()).ToApiResponse(context)
            : Result.Fail(FailureReason.Generic, Secret()).ToApiResponse(context));

        Assert.Equal(HttpStatusCode.InternalServerError, code);
        Assert.DoesNotContain("hunter2", body, StringComparison.Ordinal);
        Assert.DoesNotContain("inner-secret", body, StringComparison.Ordinal);
        Assert.Equal("ERROR_GENERIC", Json(body).GetProperty("title").GetString());
    }

    [Fact]
    public async Task FailureFromException_IsLogged()
    {
        var logs = new CapturingLoggerProvider();

        await GetAsync(context => Result.Fail(FailureReason.Generic, Secret()).ToApiResponse(context), logs: logs);

        Assert.IsType<InvalidOperationException>(Assert.Single(logs.Entries, e => e.Level == LogLevel.Error).Exception);
    }

    [Fact]
    public async Task MessageWithLineBreaks_IsEscapedInTheBody()
    {
        var (_, body) = await GetAsync(context => Result.Fail(FailureReason.BadRequest, "a\r\nforged").ToApiResponse(context));

        Assert.DoesNotContain('\n', body);
        Assert.DoesNotContain('\r', body);
    }

    [Fact]
    public async Task GenericValueTypeFailure_IsStillProblemDetails()
    {
        var (code, body) = await GetAsync(context => Result<int>.Fail(FailureReason.NotFound).ToApiResponse(context));

        Assert.Equal(HttpStatusCode.NotFound, code);
        Assert.Equal("ERROR_NOT_FOUND", Json(body).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Failure_ReturnsTheProblemDetailsFields()
    {
        var (_, body) = await GetAsync(context => Result.Fail(FailureReason.Conflict, "KEY", "some detail").ToApiResponse(context));

        Assert.Equal("some detail", Json(body).GetProperty("detail").GetString());
        Assert.Equal("/people/1", Json(body).GetProperty("instance").GetString());
        Assert.Equal(409, Json(body).GetProperty("status").GetInt32());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.10", Json(body).GetProperty("type").GetString());
    }

    [Fact]
    public async Task ValidationErrors_AreGroupedByName()
    {
        var (_, body) = await GetAsync(context => Result
            .Invalid([new("Name", "A"), new("Name", "B")], "ERROR_PERSON_INVALID")
            .ToApiResponse(context));

        Assert.Equal("ERROR_PERSON_INVALID", Json(body).GetProperty("title").GetString());
        Assert.Equal(["A", "B"], Json(body).GetProperty("errors").GetProperty("Name").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task ValidationErrors_CanBeSentAsAList()
    {
        var (_, body) = await GetAsync(context => Result.Invalid([new("Name", "A")]).ToApiResponse(context),
            options => options.ErrorResponseFormat = ErrorResponseFormat.List);

        var error = Json(body).GetProperty("errors")[0];

        Assert.Equal("Name", error.GetProperty("name").GetString());
        Assert.Equal("A", error.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData(null, 200)]
    [InlineData(200, 200)]
    [InlineData(201, 201)]
    [InlineData(202, 202)]
    public async Task Success_WithContent_UsesTheRequestedStatus(int? requested, int expected)
    {
        var (code, body) = await GetAsync(context => Result<Person>.Ok(new Person(1, "Mario")).ToApiResponse(context, requested));

        Assert.Equal(expected, (int)code);
        Assert.Equal("Mario", Json(body).GetProperty("name").GetString());
    }

    [Theory]
    [InlineData(null, 204)]
    [InlineData(202, 202)]
    public async Task Success_WithoutContent_HasNoBody(int? requested, int expected)
    {
        var (code, body) = await GetAsync(context => Result.Ok().ToApiResponse(context, requested));
        var (generic, genericBody) = await GetAsync(context => ((Result<Person>)Result.Ok()).ToApiResponse(context, requested));

        Assert.Equal(expected, (int)code);
        Assert.Equal(expected, (int)generic);
        Assert.Empty(body + genericBody);
    }

    [Fact]
    public async Task Success_WithoutRouteName_DoesNotCreate()
    {
        var (code, _) = await GetAsync(context => Result<Person>.Ok(new Person(1, "Mario")).ToApiResponse(context, (string?)null));

        Assert.Equal(HttpStatusCode.OK, code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Success_WithRouteName_Returns201WithLocation(bool generic)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        app.MapGet("/people/{id}", () => "person").WithName("person");
        app.MapGet("/create", (HttpContext context) => generic
            ? Result<Person>.Ok(new Person(5, "Mario")).ToApiResponse(context, "person", new { id = 5 })
            : Result.Ok().ToApiResponse(context, "person", new { id = 5 }));
        await app.StartAsync();

        using var response = await app.GetTestClient().GetAsync("/create");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/people/5", response.Headers.Location!.AbsolutePath);
        Assert.Equal(generic, (await response.Content.ReadAsStringAsync()).Contains("Mario", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Success_WithFileContent_ReturnsTheFile(bool stream)
    {
        using var host = new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services.AddApiResults())
                .Configure(app => app.Run(context => (stream
                    ? Result<StreamFileContent>.Ok(new(new MemoryStream("AB"u8.ToArray()), "text/plain", "a.txt")).ToApiResponse(context)
                    : Result<ByteArrayFileContent>.Ok(new("AB"u8.ToArray(), "text/plain", "a.txt")).ToApiResponse(context))
                    .ExecuteAsync(context))))
            .Build();
        await host.StartAsync();

        using var response = await host.GetTestClient().GetAsync("/");

        Assert.Equal("AB", await response.Content.ReadAsStringAsync());
        Assert.Equal("text/plain", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("a.txt", response.Content.Headers.ContentDisposition!.FileName);
    }

    [Fact]
    public async Task WithoutRegistration_UsesTheDefaults()
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider() };
        context.Response.Body = new MemoryStream();

        await Result.Fail(FailureReason.NotFound).ToApiResponse(context).ExecuteAsync(context);

        Assert.Equal(404, context.Response.StatusCode);
    }

    [Fact]
    public async Task Success_ReturnsContentOrNoContent()
    {
        var (ok, body) = await GetAsync(context => Result<Person>.Ok(new Person(1, "Mario")).ToApiResponse(context));
        var (empty, _) = await GetAsync(context => Result.Ok().ToApiResponse(context));

        Assert.Equal(HttpStatusCode.OK, ok);
        Assert.Equal("Mario", Json(body).GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.NoContent, empty);
    }

    [Fact]
    public async Task Success_WithoutContentOfAValueType_HasNoBody()
    {
        var (converted, convertedBody) = await GetAsync(context => ((Result<int>)Result.Ok()).ToApiResponse(context));
        var (mapped, mappedBody) = await GetAsync(context => Result<string?>.Ok(null).Map(value => value!.Length).ToApiResponse(context));
        var (zero, zeroBody) = await GetAsync(context => Result<int>.Ok(0).ToApiResponse(context));

        Assert.Equal(HttpStatusCode.NoContent, converted);
        Assert.Equal(HttpStatusCode.NoContent, mapped);
        Assert.Empty(convertedBody + mappedBody);
        Assert.Equal(HttpStatusCode.OK, zero);
        Assert.Equal("0", zeroBody);
    }

    [Fact]
    public async Task CustomMapping_IsUsed()
    {
        var (code, _) = await GetAsync(context => Result.Fail(FailureReason.NotFound).ToApiResponse(context),
            options => options.StatusCodesMapping[FailureReason.NotFound] = StatusCodes.Status410Gone);

        Assert.Equal(HttpStatusCode.Gone, code);
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Level, Exception? Exception)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Enqueue((logLevel, exception));

        public void Dispose() { }
    }
}
