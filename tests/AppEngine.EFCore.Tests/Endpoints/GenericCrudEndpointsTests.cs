namespace AppEngine.EFCore.Tests.Endpoints;

public class GenericCrudEndpointsTests : IAsyncLifetime
{
    public sealed record TagReadDto(int Id, string Label);

    public sealed record TagCreateDto(string? Label);

    public sealed record TagUpdateDto(string? Label);

    private sealed class CreateValidator : AbstractValidator<TagCreateDto>
    {
        public CreateValidator() => RuleFor(x => x.Label).NotEmpty().MaximumLength(20);
    }

    private sealed class UpdateValidator : AbstractValidator<TagUpdateDto>
    {
        public UpdateValidator() => RuleFor(x => x.Label).NotEmpty().MaximumLength(20);
    }

    private readonly TestDatabase db = new(withInterceptors: false);
    private IHost host = null!;
    private HttpClient client = null!;

    public Task InitializeAsync() => InitializeCoreAsync();

    public Task DisposeAsync()
    {
        client.Dispose();
        host.Dispose();
        db.Dispose();
        return Task.CompletedTask;
    }

    private async Task InitializeCoreAsync(Action<IServiceCollection>? configure = null)
    {
        host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddScoped(_ => db.CreateContext());
                    services.AddScoped<IValidator<TagCreateDto>, CreateValidator>();
                    services.AddScoped<IValidator<TagUpdateDto>, UpdateValidator>();
                    configure?.Invoke(services);
                })
                .Configure(app =>
                {
                    app.UsePathBase("/app");
                    app.UseRouting();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapCrudEndpoints<Tag, int, TagReadDto, TagCreateDto, TagUpdateDto, TestDbContext>(
                            "/tags", "Tags", "Tags",
                            e => e.Id,
                            e => new TagReadDto(e.Id, e.Label),
                            d => new Tag { Label = d.Label ?? string.Empty },
                            (e, d) => e.Label = d.Label ?? string.Empty);

                        // Entità con cancellazione logica, senza query filter nel DbContext
                        endpoints.MapCrudEndpoints<Product, int, TagReadDto, TagCreateDto, TagUpdateDto, TestDbContext>(
                            "/products", "Products", "Products",
                            e => e.Id,
                            e => new TagReadDto(e.Id, e.Name),
                            d => new Product { Name = d.Label ?? string.Empty },
                            (e, d) => e.Name = d.Label ?? string.Empty);

                        // Stesso CRUD dentro un gruppo con prefisso
                        endpoints.MapGroup("/api/v1").MapCrudEndpoints<Tag, int, TagReadDto, TagCreateDto, TagUpdateDto, TestDbContext>(
                            "/tags", "Tags", "GroupTags",
                            e => e.Id,
                            e => new TagReadDto(e.Id, e.Label),
                            d => new Tag { Label = d.Label ?? string.Empty },
                            (e, d) => e.Label = d.Label ?? string.Empty);
                    });
                }))
            .StartAsync();

        client = host.GetTestClient();
    }

    private async Task<int> SeedAsync(string label)
    {
        await using var context = db.CreateContext();
        var tag = new Tag { Label = label };
        context.Tags.Add(tag);
        await context.SaveChangesAsync();
        return tag.Id;
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    [Fact]
    public async Task GetAll_ReturnsAllItems()
    {
        await SeedAsync("a");
        await SeedAsync("b");

        var response = await client.GetAsync("/tags");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await ReadPageAsync(response);
        Assert.Equal(["a", "b"], page.Labels);
    }

    [Fact]
    public async Task GetById_ExistingAndMissing()
    {
        var id = await SeedAsync("a");

        var found = await client.GetAsync($"/tags/{id}");
        var missing = await client.GetAsync("/tags/999");

        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal("a", (await found.Content.ReadFromJsonAsync<TagReadDto>())!.Label);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1%20OR%201=1")]
    [InlineData("99999999999999999999")]
    [InlineData("..%2f..%2fetc%2fpasswd")]
    public async Task GetById_InvalidId_IsBadRequestOrNotFound_NeverServerError(string id)
    {
        var response = await client.GetAsync($"/tags/{id}");

        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound, response.StatusCode.ToString());
    }

    [Fact]
    public async Task Create_Valid_Returns201WithLocationAndBody()
    {
        var response = await client.PostAsJsonAsync("/tags", new TagCreateDto("new"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<TagReadDto>();
        Assert.Equal("new", dto!.Label);
        Assert.Equal($"/tags/{dto.Id}", response.Headers.Location!.OriginalString);

        await using var verify = db.CreateContext();
        Assert.Single(verify.Tags);
    }

    [Theory]
    [InlineData("""{"label":""}""")]
    [InlineData("""{"label":null}""")]
    [InlineData("""{}""")]
    [InlineData("""{"label":"this label is definitely longer than twenty characters"}""")]
    public async Task Create_Invalid_Returns422WithErrorsAndNothingSaved(string body)
    {
        var response = await client.PostAsync("/tags", Json(body));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(422, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("ERROR_VALIDATION", problem.RootElement.GetProperty("title").GetString());
        Assert.True(problem.RootElement.GetProperty("errors").GetProperty("Label").GetArrayLength() > 0);
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));

        await using var verify = db.CreateContext();
        Assert.Empty(verify.Tags);
    }

    [Fact]
    public async Task Create_Invalid_HonoursConfigureValidation()
    {
        client.Dispose();
        host.Dispose();
        await InitializeCoreAsync(services => services.ConfigureValidation(o => o.ErrorResponseFormat = ErrorResponseFormat.List));

        var response = await client.PostAsync("/tags", Json("""{"label":""}"""));

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, problem.RootElement.GetProperty("errors").ValueKind);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"label": 123}""")]
    public async Task Create_MalformedBody_Returns400(string body)
    {
        var response = await client.PostAsync("/tags", Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WrongContentType_Returns415()
    {
        var response = await client.PostAsync("/tags", new StringContent("""{"label":"a"}""", Encoding.UTF8, "text/plain"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Theory]
    [InlineData("';DROP TABLE Tags;--")]
    [InlineData("<script>x</script>")]
    [InlineData("' OR '1'='1")]
    public async Task Create_MaliciousLabel_IsStoredAsPlainData(string label)
    {
        var response = await client.PostAsJsonAsync("/tags", new TagCreateDto(label));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await using var verify = db.CreateContext();
        Assert.Equal(label, verify.Tags.Single().Label);
    }

    [Fact]
    public async Task Update_Existing_Returns204AndPersists()
    {
        var id = await SeedAsync("old");

        var response = await client.PutAsJsonAsync($"/tags/{id}", new TagUpdateDto("new"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var verify = db.CreateContext();
        Assert.Equal("new", verify.Tags.Single().Label);
    }

    [Fact]
    public async Task Update_Missing_Returns404()
    {
        var response = await client.PutAsJsonAsync("/tags/999", new TagUpdateDto("new"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_Invalid_Returns422AndKeepsOldValue()
    {
        var id = await SeedAsync("old");

        var response = await client.PutAsJsonAsync($"/tags/{id}", new TagUpdateDto(""));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await using var verify = db.CreateContext();
        Assert.Equal("old", verify.Tags.Single().Label);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    public void OpenApiMetadata_DeclaresValidationProblemAs422(string method)
    {
        var endpoint = host.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints
            .Single(e => e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()!.HttpMethods.Contains(method)
                && ((Microsoft.AspNetCore.Routing.RouteEndpoint)e).RoutePattern.RawText!.StartsWith("/tags", StringComparison.Ordinal));
        var statusCodes = endpoint.Metadata.GetOrderedMetadata<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>()
            .Select(m => m.StatusCode).ToList();

        Assert.Contains(422, statusCodes);
        Assert.DoesNotContain(400, statusCodes);
    }

    [Fact]
    public async Task Delete_ExistingAndMissing()
    {
        var id = await SeedAsync("a");

        var deleted = await client.DeleteAsync($"/tags/{id}");
        var again = await client.DeleteAsync($"/tags/{id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        await using var verify = db.CreateContext();
        Assert.Empty(verify.Tags);
    }

    [Theory]
    [InlineData("/api/v1/tags")]
    [InlineData("/api/v1/tags/")]
    [InlineData("/app/tags")]
    public async Task Create_UnderPrefix_LocationPointsToTheNewResource(string url)
    {
        var response = await client.PostAsJsonAsync(url, new TagCreateDto("new"));

        var dto = await response.Content.ReadFromJsonAsync<TagReadDto>();
        Assert.Equal($"{url.TrimEnd('/')}/{dto!.Id}", response.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(response.Headers.Location)).StatusCode);
    }

    [Theory]
    [InlineData("Tags_GetAll", StatusCodes.Status200OK, typeof(PaginatedList<TagReadDto>))]
    [InlineData("Tags_GetById", StatusCodes.Status200OK, typeof(TagReadDto))]
    [InlineData("Tags_GetById", StatusCodes.Status404NotFound, null)]
    [InlineData("Tags_Create", StatusCodes.Status201Created, typeof(TagReadDto))]
    [InlineData("Tags_Update", StatusCodes.Status204NoContent, null)]
    [InlineData("Tags_Update", StatusCodes.Status404NotFound, null)]
    [InlineData("Tags_Delete", StatusCodes.Status204NoContent, null)]
    [InlineData("Tags_Delete", StatusCodes.Status404NotFound, null)]
    public void OpenApiMetadata_DeclaresTheResponses(string endpointName, int statusCode, Type? bodyType)
    {
        var endpoint = host.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints
            .Single(e => e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.IEndpointNameMetadata>()?.EndpointName == endpointName);

        var response = Assert.Single(endpoint.Metadata.GetOrderedMetadata<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>(),
            m => m.StatusCode == statusCode);

        Assert.Equal(bodyType ?? typeof(void), response.Type ?? typeof(void));
    }

    private sealed record Page(List<string> Labels, int PageNumber, int PageSize, int TotalCount);

    private static async Task<Page> ReadPageAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        return new Page([.. root.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("label").GetString()!)],
            root.GetProperty("pageNumber").GetInt32(), root.GetProperty("pageSize").GetInt32(), root.GetProperty("totalCount").GetInt32());
    }

    private async Task SeedManyAsync(int count)
    {
        await using var context = db.CreateContext();
        context.Tags.AddRange(Enumerable.Range(1, count).Select(i => new Tag { Label = $"t{i}" }));
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetAll_WithoutParameters_ReturnsTheDefaultPage()
    {
        await SeedManyAsync(150);

        var page = await ReadPageAsync(await client.GetAsync("/tags"));

        Assert.Equal(20, page.Labels.Count);
        Assert.Equal("t1", page.Labels[0]);
        Assert.Equal((1, 20, 150), (page.PageNumber, page.PageSize, page.TotalCount));
    }

    [Fact]
    public async Task GetAll_SecondPageAndMaximumSize_AreHonoured()
    {
        await SeedManyAsync(150);

        var second = await ReadPageAsync(await client.GetAsync("/tags?pageNumber=2&pageSize=100"));

        Assert.Equal(50, second.Labels.Count);
        Assert.Equal("t101", second.Labels[0]);
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=-1")]
    [InlineData("pageNumber=0")]
    [InlineData("pageNumber=2147483647&pageSize=100")]
    [InlineData("pageSize=abc")]
    [InlineData("pageSize=99999999999999999999")]
    [InlineData("pageNumber=1%3BDROP%20TABLE%20Tags")]
    public async Task GetAll_InvalidPaging_Returns400(string query)
    {
        var response = await client.GetAsync($"/tags?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SoftDeletedEntity_IsHiddenFromEveryEndpoint()
    {
        int deletedId;
        await using (var context = db.CreateContext())
        {
            var deleted = new Product { Name = "gone", IsDeleted = true };
            context.Products.AddRange(deleted, new Product { Name = "alive" });
            await context.SaveChangesAsync();
            deletedId = deleted.Id;
        }

        var page = await ReadPageAsync(await client.GetAsync("/products"));
        var get = await client.GetAsync($"/products/{deletedId}");
        var put = await client.PutAsJsonAsync($"/products/{deletedId}", new TagUpdateDto("revived"));
        var delete = await client.DeleteAsync($"/products/{deletedId}");

        Assert.Equal(["alive"], page.Labels);
        Assert.Equal(1, page.TotalCount);
        Assert.All([get, put, delete], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        await using var verify = db.CreateContext();
        Assert.Equal("gone", (await verify.Products.FindAsync(deletedId))!.Name);
    }
}
