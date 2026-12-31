namespace AppEngine.Idempotency;

/// <summary>
/// Makes the requests of an action or of a controller idempotent. For minimal APIs use
/// <see cref="IdempotencyExtensions.WithEngineIdempotency{TBuilder}(TBuilder)"/>.
/// </summary>
/// <remarks>
/// <c>UseEngineIdempotency</c> must be in the pipeline, after authentication. The application does not start when the
/// attribute is on a minimal API handler without <c>WithEngineIdempotency</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public sealed class EngineIdempotencyAttribute : Attribute, IResourceFilter
{
    /// <inheritdoc />
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        IdempotencyExtensions.EnsureMiddlewareRan(context.HttpContext);
    }

    /// <inheritdoc />
    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
