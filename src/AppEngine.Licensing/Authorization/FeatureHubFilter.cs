namespace AppEngine.Licensing.Authorization;

// SignalR legge dai metodi solo IAuthorizeData e ignora il requisito dell'attributo: la funzione si controlla qui
internal sealed class FeatureHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var required = invocationContext.HubMethod.GetCustomAttributes<RequireFeatureAttribute>(inherit: true).ToArray();

        if (required.Length > 0)
        {
            var authorization = invocationContext.ServiceProvider.GetRequiredService<IAuthorizationService>();
            var user = invocationContext.Context.User ?? new ClaimsPrincipal();

            if (!(await authorization.AuthorizeAsync(user, invocationContext, required)).Succeeded)
            {
                throw new HubException(LicensingErrorKeys.FeatureNotIncluded);
            }
        }

        return await next(invocationContext);
    }
}
