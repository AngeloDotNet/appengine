namespace AppEngine.Permissions.Authorization;

internal sealed class PermissionAuthorizationHandler(IPermissionService permissions) : AuthorizationHandler<RequirePermissionAttribute>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RequirePermissionAttribute requirement)
    {
        var cancellationToken = context.Resource switch
        {
            HttpContext httpContext => httpContext.RequestAborted,
            HubInvocationContext invocation => invocation.Context.ConnectionAborted,
            _ => CancellationToken.None
        };

        if (await permissions.HasPermissionAsync(context.User, requirement.PermissionCode, cancellationToken))
        {
            context.Succeed(requirement);
        }
    }
}
