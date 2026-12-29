namespace AppEngine.Permissions.Tests;

// Utente di prova dall'intestazione "nome:ruolo1,ruolo2:tenant"; il tenant è facoltativo
internal sealed class HeaderAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public new const string Scheme = "Header";
    public const string Header = "X-User";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var value))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var parts = value.ToString().Split(':');
        var claims = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(role => new Claim(ClaimTypes.Role, role))
            .Append(new Claim("sub", parts[0]))
            .Concat(parts.Skip(2).Select(tenant => new Claim("tenant_id", tenant)));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme)));
    }
}
