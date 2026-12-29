namespace AppEngine.Auth.Identity.Services;

internal sealed partial class IdentityTokenService<TUser>(
    UserManager<TUser> users,
    SignInManager<TUser> signIn,
    IJwtBearerService tokens,
    IOptions<JwtBearerSettings> jwtSettings,
    IOptions<IdentityOptions> identityOptions,
    DummyPasswordHash<TUser> dummyHash,
    ILogger<IdentityTokenService<TUser>> logger) : IIdentityTokenService
    where TUser : class, new()
{
    // Limiti sull'input anonimo, prima di toccare il database o calcolare un hash
    private const int MaxLength = 256;

    public async Task<string?> CreateTokenAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(userName) || userName.Length > MaxLength
            || string.IsNullOrEmpty(password) || password.Length > MaxLength)
        {
            return null;
        }

        var user = await users.FindByNameAsync(userName);
        if (user is null)
        {
            dummyHash.Verify(users.PasswordHasher, password);
            LogLoginFailed("unknown");

            return null;
        }

        var userId = await users.GetUserIdAsync(user);

        // Il secondo fattore non è gestito: con la sola password non si rilascia un token
        if (users.SupportsUserTwoFactor && await users.GetTwoFactorEnabledAsync(user))
        {
            dummyHash.Verify(users.PasswordHasher, password);
            LogTwoFactorRequired(userId);

            return null;
        }

        // Letto prima della verifica: il tentativo che fa scattare il blocco ha già calcolato l'hash vero
        var alreadyLockedOut = users.SupportsUserLockout && await users.IsLockedOutAsync(user);

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
            {
                LogLockout(userId);
            }
            else
            {
                LogLoginFailed(userId);
            }

            // Utente già bloccato o non abilitato: la password non è stata verificata
            if (alreadyLockedOut || result.IsNotAllowed)
            {
                dummyHash.Verify(users.PasswordHasher, password);
            }

            return null;
        }

        var name = await users.GetUserNameAsync(user) ?? userName;

        return await tokens.CreateTokenAsync(name, await ClaimsAsync(user, userId));
    }

    private async Task<List<Claim>> ClaimsAsync(TUser user, string userId)
    {
        var principal = await signIn.CreateUserPrincipalAsync(user);
        var types = identityOptions.Value.ClaimsIdentity;

        // Il security stamp è interno a Identity; identificatore e nome si riscrivono con i tipi del token
        string[] excluded = [types.SecurityStampClaimType, types.UserIdClaimType, types.UserNameClaimType, JwtRegisteredClaimNames.Sub];

        var claims = principal.Claims
            .Where(claim => !excluded.Contains(claim.Type))
            .Select(claim => claim.Type == types.RoleClaimType ? new Claim(jwtSettings.Value.RoleClaimType, claim.Value) : claim)
            .ToList();
        claims.Add(new Claim(JwtRegisteredClaimNames.Sub, userId));

        return claims;
    }

    [LoggerMessage(EventId = 1, EventName = "AuthLoginFailed", Level = LogLevel.Warning, Message = "Login refused for user {UserId}")]
    private partial void LogLoginFailed(string userId);

    [LoggerMessage(EventId = 2, EventName = "AuthLockout", Level = LogLevel.Warning, Message = "Login refused: user {UserId} is locked out")]
    private partial void LogLockout(string userId);

    [LoggerMessage(EventId = 3, EventName = "AuthTwoFactorRequired", Level = LogLevel.Warning, Message = "Login refused: user {UserId} requires a second factor")]
    private partial void LogTwoFactorRequired(string userId);
}
