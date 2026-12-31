namespace AppEngine.Idempotency;

internal sealed partial class IdempotencyMiddleware(
    RequestDelegate next,
    IOptions<IdempotencySettings> options,
    ILogger<IdempotencyMiddleware> logger)
{
    // Segna che il middleware ha visto la richiesta, e se l'utente era già riconosciuto
    internal static readonly object SeenKey = new();

    private const int MaxKeyLength = 128;

    // La scrive il middleware di autorizzazione di ASP.NET Core, e la legge il suo EndpointMiddleware
    private const string AuthorizationRanKey = "__AuthorizationMiddlewareWithEndpointInvoked";

    private static readonly SearchValues<char> KeyChars =
        SearchValues.Create("-._0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    private static readonly string[] DefaultReplayedHeaders =
        ["Content-Type", "Content-Language", "Content-Disposition", "Location", "ETag"];

    private readonly IdempotencySettings settings = options.Value;
    private readonly string[] replayedHeaders = [.. DefaultReplayedHeaders, .. options.Value.AdditionalReplayedHeaders];
    private readonly TimeSpan lifetime = TimeSpan.FromHours(options.Value.KeyLifetimeHours);

    public async Task InvokeAsync(HttpContext context, IIdempotencyStore store)
    {
        if (context.GetEndpoint() is not { } endpoint || endpoint.Metadata.GetMetadata<EngineIdempotencyAttribute>() is null)
        {
            await next(context);
            return;
        }

        await EnsureAuthorizationRanAsync(context, endpoint);

        var authenticated = context.User.Identity?.IsAuthenticated == true;
        context.Items[SeenKey] = authenticated;

        if (!authenticated || IsReadOnly(context.Request.Method) || !context.Request.Headers.TryGetValue(settings.HeaderName, out var values))
        {
            await next(context);
            return;
        }

        if (values.Count != 1 || !TryParseKey(values[0], out var clientKey))
        {
            await ProblemAsync(context, StatusCodes.Status400BadRequest, "ERROR_IDEMPOTENCY_KEY_INVALID",
                $"Send one {settings.HeaderName} header of at most {MaxKeyLength} letters, digits, '-', '_' or '.'.");
            return;
        }

        var (issuer, userId) = FindUser(context.User);
        var key = Hash([issuer, userId, .. Scope(context), context.Request.Method, context.Request.PathBase.Add(context.Request.Path).Value ?? "", clientKey]);
        var owner = Hash(issuer, userId);
        var fingerprint = await FingerprintAsync(context.Request);

        IdempotencyReservation reservation;
        try
        {
            reservation = await store.ReserveAsync(key, owner, fingerprint, lifetime, context.RequestAborted);
        }
        catch (Exception exception) when (!context.RequestAborted.IsCancellationRequested)
        {
            LogStoreUnavailable(exception);
            await ProblemAsync(context, StatusCodes.Status503ServiceUnavailable, "ERROR_IDEMPOTENCY_STORE_UNAVAILABLE",
                "The request was not executed. Try again later with the same key.");
            return;
        }

        if (reservation.Token is null)
        {
            await AnswerRepeatedAsync(context, reservation, fingerprint);
            return;
        }

        await ExecuteAsync(context, store, key, reservation.Token);
    }

    // Prima di UseAuthorization un rifiuto verrebbe salvato e una risposta salvata ripetuta senza controllare i permessi
    private static async Task EnsureAuthorizationRanAsync(HttpContext context, Endpoint endpoint)
    {
        if (context.Items.ContainsKey(AuthorizationRanKey) || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            return;
        }

        var requiresAuthorization = endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null
            || endpoint.Metadata.GetMetadata<IAuthorizationRequirementData>() is not null
            || endpoint.Metadata.GetMetadata<AuthorizationPolicy>() is not null
            || (context.RequestServices.GetService<IAuthorizationPolicyProvider>() is { } policies
                && await policies.GetFallbackPolicyAsync() is not null);

        if (requiresAuthorization)
        {
            throw new InvalidOperationException(
                $"Call {nameof(IdempotencyExtensions.UseEngineIdempotency)} after UseAuthorization: "
                + $"the endpoint '{endpoint.DisplayName}' requires authorization.");
        }
    }

    // Una lettura non va salvata: chi ripete la stessa chiave riceverebbe dati vecchi
    private static bool IsReadOnly(string method)
        => HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);

    private static bool TryParseKey(string? value, out string key)
    {
        // La bozza IETF vuole la chiave tra virgolette, molti client la inviano senza: valgono entrambe
        key = value is ['"', .., '"'] ? value[1..^1] : value ?? "";

        return key.Length is > 0 and <= MaxKeyLength && !key.AsSpan().ContainsAnyExcept(KeyChars);
    }

    private (string Issuer, string UserId) FindUser(ClaimsPrincipal user)
    {
        var claim = string.IsNullOrWhiteSpace(settings.UserIdClaimType)
            ? user.FindFirst("sub") ?? user.FindFirst(ClaimTypes.NameIdentifier)
            : user.FindFirst(settings.UserIdClaimType);

        return string.IsNullOrEmpty(claim?.Value)
            ? throw new InvalidOperationException(
                "The authenticated user has no identifier claim, so the request cannot be deduplicated. "
                + $"Set {IdempotencySettings.SectionName}:{nameof(IdempotencySettings.UserIdClaimType)}.")
            : (claim.Issuer, claim.Value);
    }

    // Separa le chiavi di tenant diversi. Il numero dei valori evita che liste diverse diano la stessa sequenza
    private IEnumerable<string> Scope(HttpContext context)
    {
        // I nomi host non distinguono maiuscole e minuscole
        yield return context.Request.Host.Value?.ToUpperInvariant() ?? "";

        foreach (var type in settings.ScopeClaimTypes)
        {
            var values = context.User.FindAll(type).Select(claim => claim.Value).Order(StringComparer.Ordinal).ToArray();
            yield return values.Length.ToString(CultureInfo.InvariantCulture);
            foreach (var value in values)
            {
                yield return value;
            }
        }

        foreach (var name in settings.ScopeHeaderNames)
        {
            var values = context.Request.Headers[name];
            yield return values.Count.ToString(CultureInfo.InvariantCulture);
            foreach (var value in values)
            {
                yield return value ?? "";
            }
        }
    }

    // Ogni parte è preceduta dalla sua lunghezza: parti diverse non possono dare la stessa sequenza
    private static string Hash(params ReadOnlySpan<string> parts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var part in parts)
        {
            Append(hash, Encoding.UTF8.GetBytes(part));
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void Append(IncrementalHash hash, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(length, data.Length);
        hash.AppendData(length);
        hash.AppendData(data);
    }

    private static async Task<string> FingerprintAsync(HttpRequest request)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Append(hash, Encoding.UTF8.GetBytes(request.QueryString.Value ?? ""));

        request.EnableBuffering();
        request.Body.Position = 0;

        var buffer = ArrayPool<byte>.Shared.Rent(16 * 1024);
        long total = 0;
        try
        {
            int read;
            while ((read = await request.Body.ReadAsync(buffer, request.HttpContext.RequestAborted)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                total += read;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }

        request.Body.Position = 0;

        // Un corpo già consumato darebbe la stessa impronta a richieste diverse
        return total == 0 && (request.ContentLength > 0 || HasReadForm(request))
            ? throw new InvalidOperationException("The request body was read before UseEngineIdempotency. Move the middleware earlier.")
            : Convert.ToHexString(hash.GetHashAndReset());
    }

    // Senza Content-Length l'unica traccia di un form già letto è il form tenuto in memoria
    private static bool HasReadForm(HttpRequest request)
        => request.HttpContext.Features.Get<IFormFeature>()?.Form is { } form && (form.Count > 0 || form.Files.Count > 0);

    private static async Task AnswerRepeatedAsync(HttpContext context, IdempotencyReservation reservation, string fingerprint)
    {
        if (reservation.Fingerprint != fingerprint)
        {
            await ProblemAsync(context, StatusCodes.Status422UnprocessableEntity, "ERROR_IDEMPOTENCY_KEY_REUSED",
                "The key was already used for a different request.");
        }
        else if (reservation.Response is null)
        {
            await ProblemAsync(context, StatusCodes.Status409Conflict, "ERROR_IDEMPOTENCY_REQUEST_IN_PROGRESS",
                "A request with the same key is still running.");
        }
        else if (reservation.Response.Body is null)
        {
            await ProblemAsync(context, StatusCodes.Status409Conflict, "ERROR_IDEMPOTENCY_RESPONSE_UNAVAILABLE",
                "The operation was already executed, but its response was not saved.");
        }
        else
        {
            context.Response.StatusCode = reservation.Response.StatusCode;
            foreach (var (name, saved) in reservation.Response.Headers)
            {
                context.Response.Headers[name] = saved;
            }

            if (reservation.Response.Body.Length > 0)
            {
                context.Response.ContentLength = reservation.Response.Body.Length;
                await context.Response.Body.WriteAsync(reservation.Response.Body, context.RequestAborted);
            }
        }
    }

    private async Task ExecuteAsync(HttpContext context, IIdempotencyStore store, string key, string token)
    {
        var originalBody = context.Features.GetRequiredFeature<IHttpResponseBodyFeature>();
        var aborted = context.RequestAborted;
        await using var capture = new ResponseCaptureStream(originalBody.Stream, settings.MaxResponseBodyBytes);
        var captureBody = new StreamResponseBodyFeature(capture, originalBody);

        context.Features.Set<IHttpResponseBodyFeature>(captureBody);

        // Se il client si disconnette, l'operazione deve finire e il risultato va salvato per il nuovo tentativo.
        // Il timeout della richiesta, se c'è, deve invece continuare ad annullarla
        context.RequestAborted = context.Features.Get<IHttpRequestTimeoutFeature>()?.RequestTimeoutToken ?? CancellationToken.None;

        var settled = false;
        try
        {
            await next(context);
            await captureBody.CompleteAsync();

            settled = true;
            await SettleAsync(context.Response, capture, store, key, token);
        }
        finally
        {
            context.Features.Set(originalBody);
            context.RequestAborted = aborted;

            if (!settled)
            {
                await ReleaseAsync(store, key, token);
            }
        }

        if (!capture.Overflowed && capture.ToArray() is { Length: > 0 } body)
        {
            await originalBody.Stream.WriteAsync(body, aborted);
        }
    }

    private async Task SettleAsync(HttpResponse response, ResponseCaptureStream capture, IIdempotencyStore store, string key, string token)
    {
        if (IsRetryable(response.StatusCode))
        {
            await ReleaseAsync(store, key, token);
            return;
        }

        var headers = replayedHeaders
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(response.Headers.ContainsKey)
            .ToDictionary(name => name, name => response.Headers[name].Select(value => value ?? "").ToArray(), StringComparer.OrdinalIgnoreCase);

        // Un corpo compresso dopo questo middleware non si può ripetere senza Content-Encoding
        var body = capture.Overflowed || response.Headers.ContentEncoding.Count > 0 ? null : capture.ToArray();

        try
        {
            await store.CompleteAsync(key, token, new IdempotentResponse(response.StatusCode, headers, body), lifetime, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // L'operazione è eseguita: la chiave resta prenotata, così non viene ripetuta
            LogResponseNotSaved(exception);
        }
    }

    private async Task ReleaseAsync(IIdempotencyStore store, string key, string token)
    {
        try
        {
            await store.ReleaseAsync(key, token, CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogKeyNotReleased(exception);
        }
    }

    // Errori del server ed errori temporanei: la stessa richiesta può riuscire più tardi
    private static bool IsRetryable(int statusCode)
        => statusCode is >= 500 or StatusCodes.Status408RequestTimeout or StatusCodes.Status409Conflict
            or 425 or StatusCodes.Status429TooManyRequests;

    private static Task ProblemAsync(HttpContext context, int status, string title, string detail)
        => TypedResults.Problem(statusCode: status, title: title, detail: detail).ExecuteAsync(context);

    [LoggerMessage(Level = LogLevel.Error, Message = "The idempotency store is not available")]
    private partial void LogStoreUnavailable(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The response could not be saved in the idempotency store")]
    private partial void LogResponseNotSaved(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The idempotency key could not be released")]
    private partial void LogKeyNotReleased(Exception exception);
}
