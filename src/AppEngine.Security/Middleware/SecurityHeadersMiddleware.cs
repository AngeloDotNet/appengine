namespace AppEngine.Security.Middleware;

internal sealed class SecurityHeadersMiddleware(RequestDelegate next, IOptions<SecurityHeadersOptions> options)
{
    private readonly SecurityHeadersOptions options = options.Value;

    public Task InvokeAsync(HttpContext context)
    {
        // Alla partenza della risposta: a quel punto si conoscono tipo di contenuto e utente, e gli header
        // restano anche quando la risposta è riscritta dall'exception handler
        context.Response.OnStarting(static state =>
        {
            var (middleware, httpContext) = ((SecurityHeadersMiddleware, HttpContext))state;
            middleware.Apply(httpContext);

            return Task.CompletedTask;
        }, (this, context));

        return next(context);
    }

    private void Apply(HttpContext context)
    {
        var headers = context.Response.Headers;
        var isHtml = context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;

        Add(headers, "X-Content-Type-Options", options.ContentTypeOptions);
        Add(headers, "X-Frame-Options", options.FrameOptions);
        Add(headers, "Referrer-Policy", options.ReferrerPolicy);
        Add(headers, "Permissions-Policy", options.PermissionsPolicy);
        Add(headers, "Content-Security-Policy", isHtml ? options.HtmlContentSecurityPolicy : options.ContentSecurityPolicy);

        if (options.NoStoreForAuthenticatedResponses && context.User.Identity?.IsAuthenticated == true)
        {
            Add(headers, "Cache-Control", "no-store");
        }
    }

    // Un valore già impostato dall'endpoint prevale
    private static void Add(IHeaderDictionary headers, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            headers.TryAdd(name, value);
        }
    }
}
