using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using AppEngine.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AppEngine.Errors.Tests;

public class DefaultExceptionHandlerTests
{
    private const string SecretMessage = "Connection string Server=prod;Password=hunter2 failed";

    private static async Task<IHost> StartAsync(string environment, bool useDefaultProblemDetails = false, ILoggerProvider? logs = null)
    {
        var host = new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .UseEnvironment(environment)
                .ConfigureLogging(logging =>
                {
                    if (logs is not null)
                    {
                        logging.AddProvider(logs);
                    }
                })
                .ConfigureServices(services =>
                {
                    services.AddDefaultExceptionHandler();
                    if (useDefaultProblemDetails)
                    {
                        services.AddDefaultProblemDetails();
                    }
                })
                .Configure(app =>
                {
                    app.UseExceptionHandler();
                    app.Run(context => context.Request.Path.Value switch
                    {
                        "/canceled" => Canceled(context),
                        "/timeout" => throw new OperationCanceledException("downstream timeout"),
                        var p when p!.StartsWith("/fail/", StringComparison.Ordinal) => throw new InvalidOperationException("boom"),
                        "/boom" => throw new InvalidOperationException(SecretMessage),
                        "/inner" => throw new InvalidOperationException("outer", new TimeoutException("inner-secret")),
                        "/bad" => throw new BadHttpRequestException("bad request body", StatusCodes.Status400BadRequest),
                        _ => context.Response.WriteAsync("ok")
                    });
                }))
            .Build();

        await host.StartAsync();
        return host;
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> GetAsync(IHost host, string path)
    {
        using var response = await host.GetTestClient().GetAsync(path);
        var json = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, JsonDocument.Parse(json).RootElement.Clone());
    }

    [Fact]
    public async Task UnhandledException_ReturnsProblemDetailsWithStatus500()
    {
        using var host = await StartAsync(Environments.Production);

        var (status, body) = await GetAsync(host, "/boom");

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Equal(500, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("requestId", out _));
        Assert.Equal("GET /boom", body.GetProperty("instance").GetString());
    }

    [Fact]
    public async Task BadHttpRequestException_ReturnsItsStatusCode()
    {
        using var host = await StartAsync(Environments.Production);

        var (status, body) = await GetAsync(host, "/bad");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, body.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Production_DoesNotExposeStackTrace()
    {
        using var host = await StartAsync(Environments.Production);

        var (_, body) = await GetAsync(host, "/boom");

        Assert.False(body.TryGetProperty("stackTrace", out _));
    }

    [Fact]
    public async Task Development_ExposesStackTrace()
    {
        using var host = await StartAsync(Environments.Development);

        var (_, body) = await GetAsync(host, "/boom");

        Assert.True(body.TryGetProperty("stackTrace", out var stackTrace));
        Assert.Contains(nameof(DefaultExceptionHandlerTests), stackTrace.GetString() ?? string.Empty, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/boom", false)]
    [InlineData("/boom", true)]
    [InlineData("/inner", false)]
    [InlineData("/bad", false)]
    public async Task Production_DoesNotExposeExceptionDetails(string path, bool useDefaultProblemDetails)
    {
        using var host = await StartAsync(Environments.Production, useDefaultProblemDetails);

        using var response = await host.GetTestClient().GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("hunter2", body, StringComparison.Ordinal);
        Assert.DoesNotContain("inner-secret", body, StringComparison.Ordinal);
        Assert.DoesNotContain("outer", body, StringComparison.Ordinal);
        Assert.DoesNotContain("bad request body", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", body, StringComparison.Ordinal);
        Assert.Contains("traceId", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Development_ExposesExceptionTypeMessageAndInnerException()
    {
        using var host = await StartAsync(Environments.Development);

        var (_, body) = await GetAsync(host, "/inner");

        Assert.Equal(typeof(InvalidOperationException).FullName, body.GetProperty("title").GetString());
        Assert.Equal("outer", body.GetProperty("detail").GetString());
        Assert.Equal("inner-secret", body.GetProperty("innerException").GetProperty("detail").GetString());
    }

    [Fact]
    public async Task ProblemDetailsAlone_InProduction_DoesNotExposeExceptionMessage()
    {
        using var host = new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .UseEnvironment(Environments.Production)
                .ConfigureServices(services => services.AddDefaultProblemDetails())
                .Configure(app =>
                {
                    app.UseExceptionHandler();
                    app.Run(_ => throw new InvalidOperationException(SecretMessage));
                }))
            .Build();
        await host.StartAsync();

        using var response = await host.GetTestClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("hunter2", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnhandledException_IsLoggedAsErrorWithTheException()
    {
        var logs = new CapturingLoggerProvider();
        using var host = await StartAsync(Environments.Production, logs: logs);

        await GetAsync(host, "/boom");

        var entry = Assert.Single(logs.Entries, e => e.Level >= LogLevel.Error);
        Assert.IsType<InvalidOperationException>(entry.Exception);
    }

    [Fact]
    public async Task LoggedPath_HasNoLineBreaks()
    {
        var logs = new CapturingLoggerProvider();
        using var host = await StartAsync(Environments.Production, logs: logs);

        using var response = await host.GetTestClient().GetAsync("/fail/a%0D%0Aforged");

        var entry = Assert.Single(logs.Entries, e => e.Level >= LogLevel.Error);
        Assert.DoesNotContain('\n', entry.Message);
        Assert.DoesNotContain('\r', entry.Message);
    }

    [Fact]
    public async Task CanceledRequest_Returns499AndIsNotLoggedAsError()
    {
        var logs = new CapturingLoggerProvider();
        using var host = await StartAsync(Environments.Production, logs: logs);

        using var response = await host.GetTestClient().GetAsync("/canceled");

        Assert.Equal(499, (int)response.StatusCode);
        Assert.DoesNotContain(logs.Entries, e => e.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task OperationCanceledWithoutClientAbort_Returns500()
    {
        var logs = new CapturingLoggerProvider();
        using var host = await StartAsync(Environments.Production, logs: logs);

        var (status, _) = await GetAsync(host, "/timeout");

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Single(logs.Entries, e => e.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task NoException_PassesThrough()
    {
        using var host = await StartAsync(Environments.Production);

        using var response = await host.GetTestClient().GetAsync("/ok");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DefaultProblemDetails_DoesNotOverwriteHandlerFields()
    {
        using var host = await StartAsync(Environments.Production, useDefaultProblemDetails: true);

        var (status, body) = await GetAsync(host, "/boom");

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Equal("Internal Server Error", body.GetProperty("title").GetString());
        Assert.Equal("GET /boom", body.GetProperty("instance").GetString());
        Assert.True(body.TryGetProperty("traceId", out _) || body.TryGetProperty("requestId", out _));
    }
    private static Task Canceled(HttpContext context)
    {
        context.RequestAborted = new CancellationToken(canceled: true);
        throw new OperationCanceledException(context.RequestAborted);
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Enqueue((logLevel, formatter(state, exception), exception));

        public void Dispose() { }
    }
}
