namespace AppEngine.Licensing.Authorization;

internal sealed class FeatureAuthorizationHandler(ILicenseService licenses) : AuthorizationHandler<RequireFeatureAttribute>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RequireFeatureAttribute requirement)
    {
        var cancellationToken = context.Resource switch
        {
            HttpContext httpContext => httpContext.RequestAborted,
            HubInvocationContext invocation => invocation.Context.ConnectionAborted,
            _ => CancellationToken.None
        };

        if (await licenses.HasFeatureAsync(context.User, requirement.Feature, cancellationToken))
        {
            context.Succeed(requirement);
        }
    }
}
