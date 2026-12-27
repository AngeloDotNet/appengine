using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AppEngine.Validations.DependencyInjection;
using AppEngine.Validations.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AppEngine.Validations.Tests.Validation;

public class WithValidationTests
{
    public sealed record PersonDto(string? Name, int Age);

    public sealed class PersonValidator : AbstractValidator<PersonDto>
    {
        public PersonValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(10);
            RuleFor(x => x.Age).InclusiveBetween(18, 120);
        }
    }

    private static async Task<IHost> StartAsync(Action<IServiceCollection>? configure = null, bool statusCodePages = false,
        Action<IWebHostBuilder>? server = null)
    {
        return await new HostBuilder()
            .ConfigureWebHost(web => (server is null ? web.UseTestServer() : Apply(web, server))
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddValidatorsFromAssembly<PersonValidator>();
                    configure?.Invoke(services);
                })
                .Configure(app =>
                {
                    if (statusCodePages)
                    {
                        app.UseStatusCodePages();
                    }

                    app.UseRouting();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapPost("/people", (PersonDto dto) => Results.Ok(dto.Name)).WithValidation<PersonDto>();

                        // Handler without the validated model: the filter cannot find it in the arguments.
                        endpoints.MapPost("/no-model", () => Results.Ok()).WithValidation<PersonDto>();
                    });
                }))
            .StartAsync();
    }

    private static IWebHostBuilder Apply(IWebHostBuilder web, Action<IWebHostBuilder> server)
    {
        server(web);
        return web;
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    [Fact]
    public async Task ValidModel_PassesThroughToHandler()
    {
        using var host = await StartAsync();

        var response = await host.GetTestClient().PostAsJsonAsync("/people", new PersonDto("Mario", 30));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Mario", await response.Content.ReadFromJsonAsync<string>());
    }

    [Fact]
    public async Task InvalidModel_DefaultFormat_Returns422WithErrorsGroupedByProperty()
    {
        using var host = await StartAsync();

        var response = await host.GetTestClient().PostAsJsonAsync("/people", new PersonDto("", 5));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await ReadAsync(response);
        Assert.Equal(422, problem.GetProperty("status").GetInt32());
        Assert.Equal("ERROR_VALIDATION", problem.GetProperty("title").GetString());
        Assert.Equal("/people", problem.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
        var errors = problem.GetProperty("errors");
        Assert.Equal(JsonValueKind.Object, errors.ValueKind);
        Assert.True(errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("Age", out _));
    }

    [Fact]
    public async Task InvalidModel_ListFormat_ReturnsFlatArray()
    {
        using var host = await StartAsync(s => s.ConfigureValidation(o => o.ErrorResponseFormat = ErrorResponseFormat.List));

        var response = await host.GetTestClient().PostAsJsonAsync("/people", new PersonDto("", 5));

        var errors = (await ReadAsync(response)).GetProperty("errors");
        Assert.Equal(JsonValueKind.Array, errors.ValueKind);
        Assert.All(errors.EnumerateArray(), e =>
        {
            Assert.True(e.TryGetProperty("name", out _) || e.TryGetProperty("Name", out _));
            Assert.True(e.TryGetProperty("message", out _) || e.TryGetProperty("Message", out _));
        });
        Assert.True(errors.GetArrayLength() >= 2);
    }

    [Fact]
    public async Task CustomTitleFactory_IsUsed()
    {
        using var host = await StartAsync(s => s.ConfigureValidation(o =>
            o.ValidationErrorTitleMessageFactory = (ctx, errors) => $"{errors.Count} problems on {ctx.HttpContext.Request.Path}"));

        var response = await host.GetTestClient().PostAsJsonAsync("/people", new PersonDto("", 5));

        Assert.Equal("2 problems on /people", (await ReadAsync(response)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task ModelNotAmongEndpointArguments_Returns400ProblemDetails()
    {
        using var host = await StartAsync();

        var response = await host.GetTestClient().PostAsync("/no-model", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(400, (await ReadAsync(response)).GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"name":"a","age":"abc"}""")]
    [InlineData("""{"name":{"$type":"System.Diagnostics.Process"},"age":30}""")]
    [InlineData("""{"name":["a"],"age":30}""")]
    public async Task MalformedBody_WithProblemDetailsSetup_Returns400ProblemDetails(string body)
    {
        using var host = await StartAsync(s => s.AddProblemDetails(), statusCodePages: true);

        var response = await host.GetTestClient().PostAsync("/people", Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // Il limite del body lo applica Kestrel: TestServer non lo verifica
    [Fact]
    public async Task BodyOverServerLimit_Returns413ProblemDetails_NeverServerError()
    {
        using var host = await StartAsync(s => s.AddProblemDetails(), statusCodePages: true,
            server: web => web.UseKestrel(o => o.Limits.MaxRequestBodySize = 1024).UseUrls("http://127.0.0.1:0"));
        var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        using var request = new HttpRequestMessage(HttpMethod.Post, "/people") { Content = Json($$"""{"name":"{{new string('a', 4096)}}","age":30}""") };
        request.Headers.ExpectContinue = true;
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"name":"a","age":"abc"}""")]
    [InlineData("")]
    public async Task MalformedBody_Returns400_NeverServerError(string body)
    {
        using var host = await StartAsync();

        var response = await host.GetTestClient().PostAsync("/people", Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MaliciousValue_IsRejectedByRulesAndNotReflectedInResponse()
    {
        using var host = await StartAsync();
        const string payload = "<script>alert('xss')</script>";

        var response = await host.GetTestClient().PostAsJsonAsync("/people", new PersonDto(payload, 30));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("script", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VeryLongValue_IsRejectedWithoutServerError()
    {
        using var host = await StartAsync();

        var response = await host.GetTestClient().PostAsJsonAsync("/people", new PersonDto(new string('a', 1_000_000), 30));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiMetadata_DeclaresValidationProblemAs422()
    {
        using var host = await StartAsync();

        var endpoint = host.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints
            .OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>()
            .Single(e => e.RoutePattern.RawText == "/people");
        var statusCodes = endpoint.Metadata.GetOrderedMetadata<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>()
            .Select(m => m.StatusCode).ToList();

        Assert.Contains(422, statusCodes);
        Assert.DoesNotContain(400, statusCodes);
    }

    [Fact]
    public void AddValidatorsFromAssembly_RegistersValidators()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssembly<PersonValidator>();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<PersonValidator>(provider.GetRequiredService<IValidator<PersonDto>>());
    }

    [Fact]
    public void ConfigureValidation_ReturnsSameCollection_AndAppliesOptions()
    {
        var services = new ServiceCollection();

        var returned = services.ConfigureValidation(o => o.ErrorResponseFormat = ErrorResponseFormat.List);

        Assert.Same(services, returned);
        using var provider = services.BuildServiceProvider();
        Assert.Equal(ErrorResponseFormat.List,
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ValidationOptions>>().Value.ErrorResponseFormat);
    }
}
