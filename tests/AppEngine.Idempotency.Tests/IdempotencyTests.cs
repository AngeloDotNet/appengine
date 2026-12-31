namespace AppEngine.Idempotency.Tests;

public sealed class IdempotencyTests
{
    [Fact]
    public async Task SameKeyAndBody_ReturnsTheSavedResponse()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync();
        using var second = await app.PostAsync();

        Assert.Equal(1, app.Counter.Value);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal(first.Content.Headers.ContentType, second.Content.Headers.ContentType);
        Assert.Equal("{\"number\":1}", await second.Content.ReadAsStringAsync());
        Assert.Equal("{\"number\":1}", await first.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SavedResponse_DoesNotRepeatCookiesOrUnlistedHeaders()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync();
        using var second = await app.PostAsync();

        Assert.True(first.Headers.Contains("Set-Cookie"));
        Assert.False(second.Headers.Contains("Set-Cookie"));
        Assert.False(second.Headers.Contains("X-Order-Number"));
    }

    [Fact]
    public async Task AdditionalHeader_IsRepeated()
    {
        await using var app = await TestApp.StartAsync(settings: new() { ["Idempotency:AdditionalReplayedHeaders:0"] = "X-Order-Number" });

        using var first = await app.PostAsync();
        using var second = await app.PostAsync();

        Assert.Equal("1", Assert.Single(second.Headers.GetValues("X-Order-Number")));
    }

    [Fact]
    public async Task WithoutKey_RunsEveryTime()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync(key: null);
        using var second = await app.PostAsync(key: null);

        Assert.Equal(2, app.Counter.Value);
    }

    [Fact]
    public async Task AnonymousRequest_RunsEveryTime()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync(user: null);
        using var second = await app.PostAsync(user: null);

        Assert.Equal(2, app.Counter.Value);
    }

    [Fact]
    public async Task QuotedAndUnquotedKey_AreTheSame()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync(key: "\"key-1\"");
        using var second = await app.PostAsync(key: "key-1");

        Assert.Equal(1, app.Counter.Value);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"")]
    [InlineData("\"abc")]
    [InlineData("with space")]
    [InlineData("a,b")]
    [InlineData("../../etc")]
    [InlineData("<script>")]
    [InlineData("a:b*")]
    public async Task InvalidKey_IsRejectedWithoutRunning(string key)
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.PostAsync(key: key);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, app.Counter.Value);
    }

    [Fact]
    public async Task KeyOf128Characters_IsAcceptedAndOneMoreIsNot()
    {
        await using var app = await TestApp.StartAsync();

        using var accepted = await app.PostAsync(key: new string('a', 128));
        using var rejected = await app.PostAsync(key: new string('a', 129));

        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
    }

    [Fact]
    public async Task RepeatedKeyHeader_IsRejected()
    {
        await using var app = await TestApp.StartAsync();

        var context = await app.Server.SendAsync(request =>
        {
            request.Request.Method = HttpMethods.Post;
            request.Request.Path = "/orders";
            request.Request.Headers["X-User"] = "alice";
            request.Request.Headers["X-Claim"] = "sub";
            request.Request.Headers[TestApp.Key] = new[] { "first", "second" };
        });

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(0, app.Counter.Value);
    }

    [Theory]
    [InlineData("/orders", "{\"item\":2}")]
    [InlineData("/orders?copies=2", "{\"item\":1}")]
    public async Task SameKey_DifferentRequest_Gets422(string path, string body)
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync();
        using var second = await app.PostAsync(path, body: body);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task SameKey_DifferentPathOrMethod_AreSeparate()
    {
        await using var app = await TestApp.StartAsync((web, counter) =>
        {
            web.MapPost("/orders/{id}/pay", (string id) => $"{id}:{counter.Next()}").WithEngineIdempotency();
            web.MapPut("/orders/{id}/pay", (string id) => $"{id}:{counter.Next()}").WithEngineIdempotency();
        });

        using var first = await app.PostAsync("/orders/1/pay");
        using var second = await app.PostAsync("/orders/2/pay");
        using var request = new HttpRequestMessage(HttpMethod.Put, "/orders/1/pay");
        request.Headers.Add(TestApp.Key, "key-1");
        request.Headers.Add("X-User", "alice");
        request.Headers.Add("X-Claim", "sub");
        using var third = await app.Client.SendAsync(request);

        Assert.Equal(3, app.Counter.Value);
        Assert.Equal("2:2", await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SameKey_DifferentUsers_AreSeparate()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync(user: "alice");
        using var second = await app.PostAsync(user: "bob");

        Assert.Equal(2, app.Counter.Value);
        Assert.Equal("{\"number\":2}", await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SimultaneousRequests_RunOnce()
    {
        var entered = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        await using var app = await TestApp.StartAsync((web, counter) => web.MapPost("/slow", async () =>
        {
            counter.Next();
            entered.TrySetResult();
            await release.Task;
            return "done";
        }).WithEngineIdempotency());

        var first = app.PostAsync("/slow");
        await entered.Task;
        using var second = await app.PostAsync("/slow");
        release.SetResult();
        using var finished = await first;
        using var third = await app.PostAsync("/slow");

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("done", await finished.Content.ReadAsStringAsync());
        Assert.Equal("done", await third.Content.ReadAsStringAsync());
        Assert.Equal(1, app.Counter.Value);
    }

    [Theory]
    [InlineData(408)]
    [InlineData(409)]
    [InlineData(425)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task RetryableStatus_FreesTheKey(int status)
    {
        await using var app = await TestApp.StartAsync((web, counter) => web
            .MapPost("/status", () =>
            {
                counter.Next();
                return Results.StatusCode(status);
            })
            .WithEngineIdempotency());

        using var first = await app.PostAsync("/status");
        using var second = await app.PostAsync("/status");

        Assert.Equal(2, app.Counter.Value);
    }

    [Theory]
    [InlineData(204)]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(422)]
    public async Task FinalStatus_IsSaved(int status)
    {
        await using var app = await TestApp.StartAsync((web, counter) => web
            .MapPost("/status", () =>
            {
                counter.Next();
                return Results.StatusCode(status);
            })
            .WithEngineIdempotency());

        using var first = await app.PostAsync("/status");
        using var second = await app.PostAsync("/status");

        Assert.Equal((HttpStatusCode)status, second.StatusCode);
        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task Exception_FreesTheKey()
    {
        await using var app = await TestApp.StartAsync((web, counter) => web
            .MapPost("/fail", string () => counter.Next() == 1 ? throw new InvalidDataException("boom") : "ok")
            .WithEngineIdempotency());

        await Assert.ThrowsAsync<InvalidDataException>(() => app.PostAsync("/fail"));
        using var second = await app.PostAsync("/fail");

        Assert.Equal("ok", await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ResponseOverTheLimit_IsSentOnceAndNotRepeated()
    {
        var text = new string('x', 100);
        await using var app = await TestApp.StartAsync(
            (web, counter) => web.MapPost("/large", () =>
            {
                counter.Next();
                return text;
            }).WithEngineIdempotency(),
            new() { ["Idempotency:MaxResponseBodyBytes"] = "10" });

        using var first = await app.PostAsync("/large");
        using var second = await app.PostAsync("/large");

        Assert.Equal(text, await first.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("ERROR_IDEMPOTENCY_RESPONSE_UNAVAILABLE", await second.Content.ReadAsStringAsync());
        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task Operation_IsNotCancelledWhenTheClientGoesAway()
    {
        await using var app = await TestApp.StartAsync((web, _) => web
            .MapPost("/token", (HttpContext context) => context.RequestAborted.CanBeCanceled.ToString())
            .WithEngineIdempotency());

        using var response = await app.PostAsync("/token");

        Assert.Equal("False", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Key_ExpiresAfterItsLifetime()
    {
        var time = new ManualTimeProvider();
        await using var app = await TestApp.StartAsync(services: services => services.AddSingleton<TimeProvider>(time));

        using var first = await app.PostAsync();
        time.Advance(TimeSpan.FromHours(23));
        using var second = await app.PostAsync();
        time.Advance(TimeSpan.FromHours(2));
        using var third = await app.PostAsync();

        Assert.Equal(2, app.Counter.Value);
    }

    [Fact]
    public async Task FullMemoryStore_Gets503ForNewKeysOnly()
    {
        // Spazio per una sola prenotazione con la sua risposta
        await using var app = await TestApp.StartAsync(settings: new() { ["Idempotency:MemoryStoreMaxBytes"] = "700" });

        using var first = await app.PostAsync(key: "key-1");
        using var second = await app.PostAsync(key: "key-2");
        using var repeated = await app.PostAsync(key: "key-1");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, second.StatusCode);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.NotEqual(HttpStatusCode.ServiceUnavailable, repeated.StatusCode);
        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task UnavailableStore_Gets503WithoutRunning()
    {
        await using var app = await TestApp.StartAsync(services: services => services.AddSingleton<IIdempotencyStore, BrokenStore>());

        using var response = await app.PostAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, app.Counter.Value);
    }

    [Fact]
    public async Task NameIdentifierClaim_IdentifiesTheUser()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync(claim: ClaimTypes.NameIdentifier);
        using var second = await app.PostAsync(claim: ClaimTypes.NameIdentifier);

        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task ConfiguredClaim_IdentifiesTheUser()
    {
        await using var app = await TestApp.StartAsync(settings: new() { ["Idempotency:UserIdClaimType"] = "client_id" });

        using var first = await app.PostAsync(claim: "client_id");
        using var second = await app.PostAsync(claim: "client_id");

        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task UserWithoutIdentifier_FailsWithoutRunning()
    {
        await using var app = await TestApp.StartAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.PostAsync(claim: "role"));
        Assert.Equal(0, app.Counter.Value);
    }

    [Fact]
    public async Task UnmarkedEndpoint_IsNotDeduplicated()
    {
        await using var app = await TestApp.StartAsync((web, counter) => web.MapPost("/plain", () => $"{counter.Next()}"));

        using var first = await app.PostAsync("/plain");
        using var second = await app.PostAsync("/plain");

        Assert.Equal(2, app.Counter.Value);
    }

    [Fact]
    public async Task MarkedGroup_IsDeduplicated()
    {
        await using var app = await TestApp.StartAsync((web, counter) => web
            .MapGroup("/group").WithEngineIdempotency()
            .MapPost("/", () => $"{counter.Next()}"));

        using var first = await app.PostAsync("/group/");
        using var second = await app.PostAsync("/group/");

        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task ControllerAction_IsDeduplicated()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync("/mvc", body: "{\"name\":\"pen\"}");
        using var second = await app.PostAsync("/mvc", body: "{\"name\":\"pen\"}");

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("convention")]
    [InlineData("attribute")]
    [InlineData("controller")]
    public async Task MarkedEndpointWithoutMiddleware_FailsAtStartup(string marked)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        var controllers = builder.Services.AddControllers();
        if (marked == "controller")
        {
            controllers.AddApplicationPart(typeof(TestApp).Assembly);
        }

        builder.Services.AddEngineIdempotency(builder.Configuration);
        await using var app = builder.Build();
        if (marked == "convention")
        {
            app.MapPost("/orders", () => "ok").WithEngineIdempotency();
        }
        else if (marked == "attribute")
        {
            app.MapPost("/orders", [EngineIdempotency] () => "ok");
        }
        else
        {
            app.MapControllers();
        }

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());

        Assert.Contains("UseEngineIdempotency", exception.Message);
    }

    // Su un handler minimal API l'attributo non controlla l'ordine: con il middleware prima dell'autenticazione
    // i doppioni passerebbero in silenzio
    [Fact]
    public async Task AttributeOnMinimalApiHandler_FailsAtStartup()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddEngineIdempotency(builder.Configuration);
        await using var app = builder.Build();
        app.UseEngineIdempotency();
        app.MapPost("/orders", [EngineIdempotency] () => "ok");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());

        Assert.Contains("WithEngineIdempotency", exception.Message);
    }

    [Fact]
    public async Task AttributeTogetherWithTheConvention_Starts()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddEngineIdempotency(builder.Configuration);
        await using var app = builder.Build();
        app.UseEngineIdempotency();
        app.MapPost("/orders", [EngineIdempotency] () => "ok").WithEngineIdempotency();

        await app.StartAsync();
    }

    [Fact]
    public async Task NoMarkedEndpointWithoutMiddleware_Starts()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddEngineIdempotency(builder.Configuration);
        await using var app = builder.Build();
        app.MapPost("/plain", () => "ok");

        await app.StartAsync();
    }

    [Fact]
    public async Task MiddlewareOnAnotherBranch_FailsWithoutRunning()
    {
        await using var app = await TestApp.StartAsync(pipeline: web =>
        {
            web.UseAuthentication();
            web.UseAuthorization();
            web.UseWhen(context => context.Request.Path.StartsWithSegments("/other"), branch => branch.UseEngineIdempotency());
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.PostAsync());
        Assert.Equal(0, app.Counter.Value);
    }

    [Fact]
    public async Task MiddlewareBeforeAuthentication_FailsWithoutRunning()
    {
        await using var app = await TestApp.StartAsync(pipeline: web =>
        {
            web.UseRouting();
            web.UseEngineIdempotency();
            web.UseAuthentication();
            web.UseAuthorization();
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.PostAsync());
        Assert.Equal(0, app.Counter.Value);
    }

    [Fact]
    public async Task MiddlewareBeforeAuthorization_FailsWithoutRunning()
    {
        await using var app = await TestApp.StartAsync(MapProtected, pipeline: BeforeAuthorization);

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.PostAsync("/protected", tenant: "acme"));
        Assert.Equal(0, app.Counter.Value);
    }

    [Fact]
    public async Task MiddlewareBeforeAuthorization_WithFallbackPolicy_FailsWithoutRunning()
    {
        await using var app = await TestApp.StartAsync(
            services: services => services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()),
            pipeline: BeforeAuthorization);

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.PostAsync());
        Assert.Equal(0, app.Counter.Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MiddlewareBeforeAuthorization_OnOpenEndpoints_Runs(bool withFallbackPolicy)
    {
        await using var app = await TestApp.StartAsync(
            // kit-allow: anonimo — il test verifica un endpoint aperto
            (web, counter) => web.MapPost("/open", () => $"{counter.Next()}").AllowAnonymous().WithEngineIdempotency(),
            services: services =>
            {
                if (withFallbackPolicy)
                {
                    services.AddAuthorizationBuilder()
                        .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
                }
            },
            pipeline: BeforeAuthorization);

        using var first = await app.PostAsync("/open");
        using var second = await app.PostAsync("/open");

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(1, app.Counter.Value);
    }

    [Fact]
    public async Task RefusedRequest_IsNotSaved()
    {
        await using var app = await TestApp.StartAsync(MapProtected);

        using var refused = await app.PostAsync("/protected");
        using var allowed = await app.PostAsync("/protected", tenant: "acme");
        using var revoked = await app.PostAsync("/protected");

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
        Assert.Equal(1, app.Counter.Value);
    }

    private static void MapProtected(WebApplication web, Counter counter)
        => web.MapPost("/protected", () => $"{counter.Next()}")
            .RequireAuthorization(policy => policy.RequireClaim("tenant_id"))
            .WithEngineIdempotency();

    private static void BeforeAuthorization(WebApplication web)
    {
        web.UseAuthentication();
        web.UseEngineIdempotency();
        web.UseAuthorization();
    }

    [Fact]
    public void UseWithoutAdd_Fails()
    {
        var app = WebApplication.CreateBuilder().Build();

        Assert.Throws<InvalidOperationException>(() => app.UseEngineIdempotency());
    }

    [Theory]
    [InlineData("HeaderName", "Authorization")]
    [InlineData("HeaderName", "with space")]
    [InlineData("KeyLifetimeHours", "0")]
    [InlineData("KeyLifetimeHours", "721")]
    [InlineData("MaxResponseBodyBytes", "-1")]
    [InlineData("MemoryStoreMaxBytes", "0")]
    [InlineData("MaxStoredBytesPerUser", "0")]
    [InlineData("ScopeClaimTypes:0", " ")]
    [InlineData("ReservationSeconds", "0")]
    [InlineData("ReservationSeconds", "3601")]
    [InlineData("ScopeHeaderNames:0", "bad header")]
    [InlineData("AdditionalReplayedHeaders:0", "set-cookie")]
    [InlineData("AdditionalReplayedHeaders:0", "bad header")]
    public async Task InvalidSettings_FailAtStartup(string name, string value)
        => await Assert.ThrowsAsync<OptionsValidationException>(
            () => TestApp.StartAsync(settings: new() { [$"Idempotency:{name}"] = value }));

    [Fact]
    public async Task UnknownSetting_FailsAtStartup()
        => await Assert.ThrowsAsync<InvalidOperationException>(
            () => TestApp.StartAsync(settings: new() { ["Idempotency:KeyLifetime"] = "1" }));

    [Fact]
    public async Task RequestTimeout_StillCancelsTheOperationAndFreesTheKey()
    {
        await using var app = await TestApp.StartAsync(
            (web, counter) => web.MapPost("/timeout", async (HttpContext context) =>
            {
                if (counter.Next() == 1)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), context.RequestAborted);
                }

                return "done";
            }).WithRequestTimeout(TimeSpan.FromMilliseconds(100)).WithEngineIdempotency(),
            services: services => services.AddRequestTimeouts(),
            pipeline: web =>
            {
                web.UseRouting();
                web.UseRequestTimeouts();
                web.UseAuthentication();
                web.UseAuthorization();
                web.UseEngineIdempotency();
            });

        using var first = await app.PostAsync("/timeout");
        using var second = await app.PostAsync("/timeout");

        Assert.Equal(HttpStatusCode.GatewayTimeout, first.StatusCode);
        Assert.Equal("done", await second.Content.ReadAsStringAsync());
        Assert.Equal(2, app.Counter.Value);
    }

    [Fact]
    public async Task ScopedStore_IsResolvedForEveryRequest()
    {
        var created = new Counter();
        await using var app = await TestApp.StartAsync(services: services => services.AddScoped<IIdempotencyStore>(_ =>
        {
            created.Next();
            return new BrokenStore();
        }));

        using var first = await app.PostAsync();
        using var second = await app.PostAsync();

        Assert.Equal(2, created.Value);
    }

    [Fact]
    public async Task ResponseNotFittingTheMemoryStore_DoesNotKeepItsHeaders()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Idempotency:MemoryStoreMaxBytes"] = "700" })
            .Build();
        await using var services = new ServiceCollection().AddEngineIdempotency(configuration).BuildServiceProvider();
        var store = services.GetRequiredService<IIdempotencyStore>();
        var headers = new Dictionary<string, string[]> { ["Location"] = [new string('a', 1000)] };

        var reservation = await store.ReserveAsync("key", "owner", "print", TimeSpan.FromHours(1), CancellationToken.None);
        await store.CompleteAsync("key", reservation.Token!, new IdempotentResponse(201, headers, [1]), TimeSpan.FromHours(1), CancellationToken.None);
        var saved = await store.ReserveAsync("key", "owner", "print", TimeSpan.FromHours(1), CancellationToken.None);

        Assert.Null(saved.Response!.Body);
        Assert.Empty(saved.Response.Headers);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClientDisconnection_DoesNotCancelTheOperation(bool withTimeouts)
    {
        var entered = new TaskCompletionSource();
        var disconnected = new TaskCompletionSource();
        var cancelled = new TaskCompletionSource<bool>();
        await using var app = await TestApp.StartAsync(
            (web, _) => web.MapPost("/slow", async (HttpContext context) =>
            {
                entered.SetResult();
                await disconnected.Task;
                cancelled.SetResult(context.RequestAborted.IsCancellationRequested);
                return "done";
            }).WithEngineIdempotency(),
            services: services => services.AddRequestTimeouts(options => options.DefaultPolicy = new() { Timeout = TimeSpan.FromMinutes(1) }),
            pipeline: web =>
            {
                web.Use(async (context, next) =>
                {
                    using var registration = context.RequestAborted.Register(() => disconnected.TrySetResult());
                    await next(context);
                });
                web.UseRouting();
                if (withTimeouts)
                {
                    web.UseRequestTimeouts();
                }

                web.UseAuthentication();
                web.UseAuthorization();
                web.UseEngineIdempotency();
            });
        using var client = new CancellationTokenSource();

        var request = app.PostAsync("/slow", cancellationToken: client.Token);
        await entered.Task;
        await client.CancelAsync();

        Assert.False(await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
    }

    [Fact]
    public async Task UserOverTheirQuota_DoesNotBlockOtherUsers()
    {
        var time = new ManualTimeProvider();
        // Spazio per una sola prenotazione con la sua risposta per ogni utente
        await using var app = await TestApp.StartAsync(
            settings: new() { ["Idempotency:MaxStoredBytesPerUser"] = "700" },
            services: services => services.AddSingleton<TimeProvider>(time));

        using var first = await app.PostAsync(key: "key-1");
        using var over = await app.PostAsync(key: "key-2");
        using var other = await app.PostAsync(key: "key-2", user: "bob");
        time.Advance(TimeSpan.FromHours(25));
        using var later = await app.PostAsync(key: "key-3");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, over.StatusCode);
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
        Assert.Equal(HttpStatusCode.Created, later.StatusCode);
    }

    [Fact]
    public async Task SameKey_DifferentHosts_AreSeparate()
    {
        await using var app = await TestApp.StartAsync();

        using var first = await app.PostAsync("http://a.example.test/orders");
        using var second = await app.PostAsync("http://b.example.test/orders");
        using var repeated = await app.PostAsync("http://A.EXAMPLE.TEST/orders");

        Assert.Equal(2, app.Counter.Value);
    }

    [Fact]
    public async Task SameKey_DifferentScopeClaim_IsSeparate()
    {
        await using var app = await TestApp.StartAsync(settings: new() { ["Idempotency:ScopeClaimTypes:0"] = "tenant_id" });

        using var first = await app.PostAsync(tenant: "a");
        using var second = await app.PostAsync(tenant: "b");
        using var none = await app.PostAsync();
        using var repeated = await app.PostAsync(tenant: "a");

        Assert.Equal(3, app.Counter.Value);
        Assert.Equal("{\"number\":1}", await repeated.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SameKey_DifferentScopeHeader_IsSeparate()
    {
        await using var app = await TestApp.StartAsync(settings: new() { ["Idempotency:ScopeHeaderNames:0"] = "X-Shop" });

        app.Client.DefaultRequestHeaders.Add("X-Shop", "a");
        using var first = await app.PostAsync();
        app.Client.DefaultRequestHeaders.Remove("X-Shop");
        app.Client.DefaultRequestHeaders.Add("X-Shop", "b");
        using var second = await app.PostAsync();
        using var repeated = await app.PostAsync();

        Assert.Equal(2, app.Counter.Value);
        Assert.Equal("{\"number\":2}", await repeated.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task FormReadBeforeTheMiddleware_WithoutContentLength_FailsWithoutRunning()
    {
        await using var app = await TestApp.StartAsync(pipeline: web =>
        {
            web.UseAuthentication();
            web.UseAuthorization();
            web.Use(async (context, next) =>
            {
                await context.Request.ReadFormAsync();
                await next(context);
            });
            web.UseEngineIdempotency();
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders");
        request.Content = new ChunkedFormContent("item=1");
        request.Headers.Add(TestApp.Key, "key-1");
        request.Headers.Add("X-User", "alice");
        request.Headers.Add("X-Claim", "sub");

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Client.SendAsync(request));
        Assert.Equal(0, app.Counter.Value);
    }

    // Contenuto di lunghezza sconosciuta: la richiesta parte senza Content-Length
    private sealed class ChunkedFormContent : HttpContent
    {
        private readonly byte[] body;

        public ChunkedFormContent(string form)
        {
            body = Encoding.UTF8.GetBytes(form);
            Headers.ContentType = new("application/x-www-form-urlencoded");
        }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(body).AsTask();

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    [InlineData("TRACE")]
    public async Task ReadOnlyMethodOfAMarkedGroup_RunsEveryTime(string method)
    {
        await using var app = await TestApp.StartAsync((web, counter) => web
            .MapGroup("/group").WithEngineIdempotency()
            .MapMethods("/", [method], () => $"{counter.Next()}"));
        app.Client.DefaultRequestHeaders.Add(TestApp.Key, "key-1");
        app.Client.DefaultRequestHeaders.Add("X-User", "alice");
        app.Client.DefaultRequestHeaders.Add("X-Claim", "sub");

        using var first = await app.Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/group/"));
        using var second = await app.Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/group/"));

        Assert.Equal(2, app.Counter.Value);
    }

    private sealed class BrokenStore : IIdempotencyStore
    {
        public Task<IdempotencyReservation> ReserveAsync(string key, string owner, string fingerprint, TimeSpan lifetime, CancellationToken cancellationToken)
            => throw new TimeoutException("secret server name");

        public Task CompleteAsync(string key, string token, IdempotentResponse response, TimeSpan lifetime, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task ReleaseAsync(string key, string token, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan by) => now += by;
    }
}

[ApiController]
[Route("mvc")]
public sealed class IdempotentController : ControllerBase
{
    [HttpPost]
    [EngineIdempotency]
    public ActionResult<Item> Post(Item item) => Ok(item with { Name = $"{item.Name}-{Guid.NewGuid():N}" });
}

public sealed record Item(string Name);
