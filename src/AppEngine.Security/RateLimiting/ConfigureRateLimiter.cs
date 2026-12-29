namespace AppEngine.Security.RateLimiting;

internal sealed class ConfigureRateLimiter(IOptions<RateLimitingOptions> options) : IConfigureOptions<RateLimiterOptions>
{
    public void Configure(RateLimiterOptions limiter)
    {
        var limits = options.Value;

        limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        limiter.OnRejected ??= WriteRejectionAsync;

        var global = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var user = RateLimitPartitionKeys.ForUser(context);

            return user is null
                ? FixedWindow(RateLimitPartitionKeys.ForAddress(context), limits.AnonymousPermitLimit, limits.Window)
                : FixedWindow(user, limits.AuthenticatedPermitLimit, limits.Window);
        });

        // Un limite globale già impostato dall'applicazione resta valido insieme a questo
        limiter.GlobalLimiter = limiter.GlobalLimiter is null
            ? global
            : PartitionedRateLimiter.CreateChained(limiter.GlobalLimiter, global);

        limiter.AddPolicy(RateLimitPolicyNames.Strict, context =>
            FixedWindow(RateLimitPartitionKeys.ForAddress(context), limits.StrictPermitLimit, limits.StrictWindow));
    }

    private static RateLimitPartition<string> FixedWindow(string key, int permitLimit, TimeSpan window)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0
        });

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(context.HttpContext);
    }
}
