namespace AppEngine.Permissions.Authorization;

// SignalR legge dai metodi solo IAuthorizeData e ignora il requisito dell'attributo: il permesso si controlla qui
internal sealed class PermissionHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var required = invocationContext.HubMethod.GetCustomAttributes<RequirePermissionAttribute>(inherit: true).ToArray();

        if (required.Length > 0)
        {
            var authorization = invocationContext.ServiceProvider.GetRequiredService<IAuthorizationService>();
            var user = invocationContext.Context.User ?? new ClaimsPrincipal();

            if (!(await authorization.AuthorizeAsync(user, invocationContext, required)).Succeeded)
            {
                throw new HubException(PermissionErrorKeys.Denied);
            }
        }

        return await next(invocationContext);
    }
}
