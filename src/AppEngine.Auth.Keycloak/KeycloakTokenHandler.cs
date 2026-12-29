namespace AppEngine.Auth.Keycloak;

internal sealed class KeycloakTokenHandler(string clientId) : JsonWebTokenHandler
{
    public override async Task<TokenValidationResult> ValidateTokenAsync(string token, TokenValidationParameters validationParameters)
    {
        var result = await base.ValidateTokenAsync(token, validationParameters);
        if (!result.IsValid)
        {
            return result;
        }

        // L'ID token ha come destinatario il client: senza questo controllo passerebbe come access token
        if (result.ClaimsIdentity.FindFirst("typ")?.Value != "Bearer")
        {
            return new TokenValidationResult
            {
                IsValid = false,
                Exception = new SecurityTokenValidationException("The token is not an access token")
            };
        }

        KeycloakRoles.AddTo(result.ClaimsIdentity, clientId);

        return result;
    }
}
