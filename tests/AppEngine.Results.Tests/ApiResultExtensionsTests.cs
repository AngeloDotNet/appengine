using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OperationResults;
using OperationResults.AspNetCore.Http;

namespace AppEngine.Results.Tests;

public class ApiResultExtensionsTests
{
    private sealed record Person(int Id, string Name);

    private static Exception Secret() => new InvalidOperationException("Password=hunter2\r\nforged", new TimeoutException("inner-secret"));

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(Func<HttpContext, IResult> endpoint,
        Action<OperationResultOptions>? options = null, ILoggerProvider? logs = null)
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

    public static TheoryData<int, int, string> Mapping => new()
    {
        { FailureReasons.ClientError, 400, "ERROR_BAD_REQUEST" },
        { FailureReasons.Unauthorized, 401, "ERROR_UNAUTHORIZED" },
        { FailureReasons.Forbidden, 403, "ERROR_FORBIDDEN" },
        { FailureReasons.ItemNotFound, 404, "ERROR_NOT_FOUND" },
        { FailureReasons.Conflict, 409, "ERROR_CONFLICT" },
        { FailureReasons.InvalidRequest, 406, "ERROR_INVALID_REQUEST" },
        { FailureReasons.Timeout, 408, "ERROR_TIMEOUT" },
        { FailureReasons.InvalidFile, 415, "ERROR_INVALID_FILE" },
        { FailureReasons.InvalidContent, 422, "ERROR_BUSINESS_RULE" },
        { FailureReasons.DatabaseError, 500, "ERROR_GENERIC" },
        { FailureReasons.NetworkError, 500, "ERROR_GENERIC" },
        { FailureReasons.GenericError, 500, "ERROR_GENERIC" },
        { FailureReasons.ServiceUnavailable, 503, "ERROR_SERVICE_UNAVAILABLE" }
    };

    [Theory]
    [MemberData(nameof(Mapping))]
    public async Task Failure_WithoutMessage_ReturnsStatusAndTranslationKey(int reason, int status, string key)
    {
        var (code, body) = await GetAsync(context => Result.Fail(reason).ToApiResponse(context));

        Assert.Equal(status, (int)code);
        Assert.Equal(key, Json(body).GetProperty("title").GetString());
        Assert.True(Json(body).TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Failure_WithApplicationKey_KeepsIt()
    {
        var (_, body) = await GetAsync(context => Result.Fail(FailureReasons.Conflict, "ERROR_PERSON_ALREADY_EXISTS").ToApiResponse(context));

        Assert.Equal("ERROR_PERSON_ALREADY_EXISTS", Json(body).GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidationErrors_Return422WithErrors(bool generic)
    {
        var error = new ValidationError("Name", "ERROR_FIELD_REQUIRED");

        var (code, body) = await GetAsync(context => generic
            ? Result<Person>.Fail(FailureReasons.ClientError, error).ToApiResponse(context)
            : Result.Fail(FailureReasons.ClientError, error).ToApiResponse(context));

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
            ? Result<Person>.Fail(FailureReasons.DatabaseError, Secret()).ToApiResponse(context)
            : Result.Fail(FailureReasons.DatabaseError, Secret()).ToApiResponse(context));

        Assert.Equal(HttpStatusCode.InternalServerError, code);
        Assert.DoesNotContain("hunter2", body, StringComparison.Ordinal);
        Assert.DoesNotContain("inner-secret", body, StringComparison.Ordinal);
        Assert.Equal("ERROR_GENERIC", Json(body).GetProperty("title").GetString());
    }

    [Fact]
    public async Task FailureFromException_IsLogged()
    {
        var logs = new CapturingLoggerProvider();

        await GetAsync(context => Result.Fail(FailureReasons.DatabaseError, Secret()).ToApiResponse(context), logs: logs);

        Assert.IsType<InvalidOperationException>(Assert.Single(logs.Entries, e => e.Level == LogLevel.Error).Exception);
    }

    [Fact]
    public async Task MessageWithLineBreaks_IsEscapedInTheBody()
    {
        var (_, body) = await GetAsync(context => Result.Fail(FailureReasons.ClientError, "a\r\nforged").ToApiResponse(context));

        Assert.DoesNotContain('\n', body);
        Assert.DoesNotContain('\r', body);
    }

    [Fact]
    public async Task GenericValueTypeFailure_IsStillProblemDetails()
    {
        var (code, body) = await GetAsync(context => Result<int>.Fail(FailureReasons.ItemNotFound).ToApiResponse(context));

        Assert.Equal(HttpStatusCode.NotFound, code);
        Assert.Equal("ERROR_NOT_FOUND", Json(body).GetProperty("title").GetString());
    }

    [Fact]
    public async Task FailureWithContent_ReturnsTheContent()
    {
        var (code, body) = await GetAsync(context => Result<Person>
            .Fail(FailureReasons.Conflict, new Person(7, "Existing"), (IEnumerable<ValidationError>?)null)
            .ToApiResponse(context));

        Assert.Equal(HttpStatusCode.Conflict, code);
        Assert.Equal(7, Json(body).GetProperty("id").GetInt32());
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
    public async Task CustomMapping_IsUsed()
    {
        var (code, _) = await GetAsync(context => Result.Fail(FailureReasons.ItemNotFound).ToApiResponse(context),
            options => options.StatusCodesMapping[FailureReasons.ItemNotFound] = StatusCodes.Status410Gone);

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
