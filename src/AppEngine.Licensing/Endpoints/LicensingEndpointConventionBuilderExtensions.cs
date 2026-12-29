namespace AppEngine.Licensing.Endpoints;

/// <summary>
/// Extension methods to protect endpoints with licenses.
/// </summary>
public static class LicensingEndpointConventionBuilderExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        /// Requires a licensed feature on an endpoint or a group.
        /// </summary>
        /// <param name="feature">The code of the feature.</param>
        /// <returns>The same builder.</returns>
        public TBuilder RequireFeature(string feature)
        {
            ArgumentNullException.ThrowIfNull(builder);

            return builder.RequireAuthorization(new RequireFeatureAttribute(feature));
        }

        /// <summary>
        /// Consumes one unit of a quota before the endpoint runs, and gives it back when the request fails:
        /// an exception, or a status of 400 or more.
        /// </summary>
        /// <param name="quota">The code of the quota.</param>
        /// <returns>The same builder.</returns>
        /// <remarks>
        /// Without units left the response is 429 (<c>ERROR_QUOTA_EXCEEDED</c>); without a license that includes
        /// the quota it is 403 (<c>ERROR_QUOTA_NOT_INCLUDED</c>). The endpoint requires authorization.
        /// </remarks>
        public TBuilder ConsumeQuota(string quota)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentException.ThrowIfNullOrWhiteSpace(quota);

            builder.RequireAuthorization();

            return builder.AddEndpointFilter(async (invocation, next) =>
            {
                var http = invocation.HttpContext;
                var quotas = http.RequestServices.GetRequiredService<IQuotaService>();
                var result = await quotas.ConsumeAsync(http.User, quota, cancellationToken: http.RequestAborted);

                if (result.Receipt is not { } receipt)
                {
                    return result.Status == QuotaStatus.Exceeded
                        ? TypedResults.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: LicensingErrorKeys.QuotaExceeded)
                        : TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden, title: LicensingErrorKeys.QuotaNotIncluded);
                }

                var succeeded = false;

                try
                {
                    var response = await next(invocation);

                    // Forbid, Challenge e simili scrivono lo stato solo quando vengono eseguiti: si decide dopo
                    if (response is IResult pending && KnownStatusOf(pending) is null)
                    {
                        succeeded = true;

                        return new RefundingResult(pending, quotas, receipt);
                    }

                    succeeded = StatusOf(response, http) < StatusCodes.Status400BadRequest;

                    return response;
                }
                finally
                {
                    // Anche se il client ha annullato la richiesta l'unità va restituita
                    if (!succeeded)
                    {
                        await quotas.RefundAsync(receipt, CancellationToken.None);
                    }
                }
            });
        }
    }

    private static int StatusOf(object? response, HttpContext http) => KnownStatusOf(response) ?? http.Response.StatusCode;

    private static int? KnownStatusOf(object? response)
    {
        // Results<A, B> racchiude il risultato scelto
        while (response is INestedHttpResult nested)
        {
            response = nested.Result;
        }

        return (response as IStatusCodeHttpResult)?.StatusCode;
    }

    private sealed class RefundingResult(IResult inner, IQuotaService quotas, QuotaReceipt receipt) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            var succeeded = false;

            try
            {
                await inner.ExecuteAsync(httpContext);
                succeeded = httpContext.Response.StatusCode < StatusCodes.Status400BadRequest;
            }
            finally
            {
                if (!succeeded)
                {
                    await quotas.RefundAsync(receipt, CancellationToken.None);
                }
            }
        }
    }
}
