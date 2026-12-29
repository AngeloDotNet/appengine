namespace AppEngine.IntegrationTests;

public sealed class ApplicationTests
{
    private static JsonContent Note(string text) => JsonContent.Create(new NoteInput(text));

    private static async Task<JsonElement> BodyAsync(HttpResponseMessage response)
        => await response.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task A_note_is_visible_only_to_the_tenant_of_the_token()
    {
        await using var application = await Application.StartAsync();
        var anna = await application.TokenAsync("anna", "tenant-a");
        var luca = await application.TokenAsync("luca", "tenant-b");

        var created = await application.SendAsync(HttpMethod.Post, "/notes", anna, Note("mine"));
        var url = created.Headers.Location!.OriginalString;
        var own = await application.SendAsync(HttpMethod.Get, url, anna);
        var foreign = await application.SendAsync(HttpMethod.Get, url, luca);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("tenant-a", (await BodyAsync(own)).GetProperty("tenantId").GetString());
        Assert.Equal("no-store", own.Headers.CacheControl!.ToString());
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    [Fact]
    public async Task A_user_without_tenant_cannot_write()
    {
        await using var application = await Application.StartAsync();
        var token = await application.TokenAsync("anna", null);

        var response = await application.SendAsync(HttpMethod.Post, "/notes", token, Note("forged"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-token")]
    [InlineData("tampered")]
    public async Task Without_a_valid_token_the_answer_is_401_with_security_headers(string? token)
    {
        await using var application = await Application.StartAsync();
        if (token == "tampered")
        {
            var valid = await application.TokenAsync("anna", "tenant-a");
            var parts = valid.Split('.');
            var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes("""{"tenant_id":"tenant-b"}""")).TrimEnd('=');
            token = $"{parts[0]}.{payload}.{parts[2]}";
        }

        var response = await application.SendAsync(HttpMethod.Get, "/notes", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Theory]
    [InlineData("""{"text":""}""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("""{"text":"012345678901234567890123456789012345678901234567890"}""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("""{"text":""", HttpStatusCode.BadRequest)]
    public async Task Invalid_input_is_rejected(string json, HttpStatusCode expected)
    {
        await using var application = await Application.StartAsync();
        var token = await application.TokenAsync("anna", "tenant-a");

        var response = await application.SendAsync(HttpMethod.Post, "/notes", token,
            new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task An_unhandled_error_does_not_show_its_detail()
    {
        await using var application = await Application.StartAsync();

        var response = await application.SendAsync(HttpMethod.Get, "/boom");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("internal detail", body);
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Over_the_limit_a_user_gets_429_while_another_does_not()
    {
        await using var application = await Application.StartAsync(permitLimit: 1);
        var anna = await application.TokenAsync("anna", "tenant-a");
        var luca = await application.TokenAsync("luca", "tenant-a");
        await application.SendAsync(HttpMethod.Get, "/notes", anna);

        var limited = await application.SendAsync(HttpMethod.Get, "/notes", anna);
        var other = await application.SendAsync(HttpMethod.Get, "/notes", luca);

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task In_development_the_document_describes_the_endpoints()
    {
        await using var application = await Application.StartAsync("Development");

        var response = await application.SendAsync(HttpMethod.Get, "/openapi/v1.json");
        var paths = (await BodyAsync(response)).GetProperty("paths");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(paths.TryGetProperty("/notes", out _));
    }

    [Fact]
    public async Task Outside_development_the_document_is_not_exposed()
    {
        await using var application = await Application.StartAsync();

        var response = await application.SendAsync(HttpMethod.Get, "/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
