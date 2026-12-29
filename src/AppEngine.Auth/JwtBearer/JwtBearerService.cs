namespace AppEngine.Auth.JwtBearer;

/// <summary>
/// Default implementation of <see cref="IJwtBearerService"/>, based on the configured <see cref="JwtBearerSettings"/>.
/// </summary>
public class JwtBearerService : IJwtBearerService
{
    // Chiave costruita una sola volta: le impostazioni non cambiano dopo l'avvio
    private readonly SymmetricSecurityKey signingKey;

    private readonly TimeProvider clock = TimeProvider.System;

    /// <summary>
    /// Initializes a new instance of the <see cref="JwtBearerService"/> class.
    /// </summary>
    /// <param name="jwtBearerSettingsOptions">The options with the settings used to create and validate tokens.</param>
    public JwtBearerService(IOptions<JwtBearerSettings> jwtBearerSettingsOptions)
    {
        JwtBearerSettings = jwtBearerSettingsOptions?.Value ?? throw new ArgumentNullException(nameof(jwtBearerSettingsOptions));
        signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtBearerSettings.SecurityKey));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="JwtBearerService"/> class with the clock used to create the tokens.
    /// The validation of a token keeps using the system clock.
    /// </summary>
    /// <param name="jwtBearerSettingsOptions">The options with the settings used to create and validate tokens.</param>
    /// <param name="timeProvider">The clock that sets the issue and expiration times.</param>
    public JwtBearerService(IOptions<JwtBearerSettings> jwtBearerSettingsOptions, TimeProvider timeProvider) : this(jwtBearerSettingsOptions)
    {
        clock = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    /// <summary>
    /// Gets the settings used to create and validate tokens.
    /// </summary>
    protected JwtBearerSettings JwtBearerSettings { get; }

    /// <inheritdoc />
    public virtual Task<string> CreateTokenAsync(string userName, IList<Claim>? claims = null, string? issuer = null, string? audience = null,
        DateTime? absoluteExpiration = null)
    {
        var now = clock.GetUtcNow().UtcDateTime;

        if (absoluteExpiration.HasValue && absoluteExpiration.Value < now)
        {
            throw new ArgumentException("The expiration date must be greater than or equal to the current date and time.", nameof(absoluteExpiration));
        }

        claims ??= [];
        claims.Update(JwtBearerSettings.NameClaimType, userName);
        claims.Update(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString());

        var securityTokenDescriptor = new SecurityTokenDescriptor()
        {
            Subject = new ClaimsIdentity(claims, JwtBearerSettings.SchemeName, JwtBearerSettings.NameClaimType, JwtBearerSettings.RoleClaimType),
            Issuer = issuer ?? JwtBearerSettings.Issuers?.FirstOrDefault(),
            Audience = audience ?? JwtBearerSettings.Audiences?.FirstOrDefault(),
            IssuedAt = now,
            NotBefore = now.Add(-JwtBearerSettings.ClockSkew),
            Expires = absoluteExpiration ?? now.Add(ConfiguredLifetime()),
            SigningCredentials = new SigningCredentials(signingKey, JwtBearerSettings.Algorithm)
        };

        var tokenHandler = new JsonWebTokenHandler();
        var token = tokenHandler.CreateToken(securityTokenDescriptor);

        return Task.FromResult(token);
    }

    // La validazione all'avvio si salta se il servizio è costruito a mano: senza durata non si emette il token
    private TimeSpan ConfiguredLifetime() => JwtBearerSettings.ExpirationTime is { } lifetime && lifetime > TimeSpan.Zero
        ? lifetime
        : throw new InvalidOperationException($"{nameof(JwtBearerSettings.ExpirationTime)} must be configured when no explicit expiration is given.");

    /// <inheritdoc />
    public virtual async Task<ClaimsPrincipal> ValidateTokenAsync(string token, bool validateLifetime = true, CancellationToken cancellationToken = default)
    {
        // La validazione è solo CPU: l'annullamento si controlla prima di iniziare
        cancellationToken.ThrowIfCancellationRequested();

        // Il limite di dimensione si controlla prima di qualunque parsing, per non spendere CPU su token enormi
        if (Encoding.UTF8.GetByteCount(token) > JwtBearerSettings.MaxTokenSizeBytes)
        {
            throw new SecurityTokenException("Token exceeds the maximum allowed size");
        }

        var tokenHandler = new JsonWebTokenHandler();

        if (!tokenHandler.CanReadToken(token))
        {
            throw new SecurityTokenException("Token is not a well formed Json Web Token (JWT)");
        }

        // Il conteggio non si fida del contenuto: si legge solo il payload, prima della firma
        if (ReadClaimCount(tokenHandler, token) > JwtBearerSettings.MaxClaims)
        {
            throw new SecurityTokenException("Token contains too many claims");
        }

        var tokenValidationParameters = new TokenValidationParameters
        {
            AuthenticationType = JwtBearerSettings.SchemeName,
            NameClaimType = JwtBearerSettings.NameClaimType,
            RoleClaimType = JwtBearerSettings.RoleClaimType,
            ValidateIssuer = JwtBearerSettings.Issuers?.Length > 0,
            ValidIssuers = JwtBearerSettings.Issuers,
            ValidateAudience = JwtBearerSettings.Audiences?.Length > 0,
            ValidAudiences = JwtBearerSettings.Audiences,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            RequireExpirationTime = true,
            ValidateLifetime = validateLifetime,
            ClockSkew = JwtBearerSettings.ClockSkew
        };

        var validationResult = await tokenHandler.ValidateTokenAsync(token, tokenValidationParameters);

        if (!validationResult.IsValid || validationResult.SecurityToken is not JsonWebToken jsonWebToken || jsonWebToken.Alg != JwtBearerSettings.Algorithm)
        {
            throw new SecurityTokenException("Token is expired or invalid", validationResult.Exception);
        }

        var principal = new ClaimsPrincipal(validationResult.ClaimsIdentity);
        return principal;
    }

    // Conta i claim del payload senza verificare la firma; un payload non leggibile è un token non valido
    private static int ReadClaimCount(JsonWebTokenHandler tokenHandler, string token)
    {
        try
        {
            return tokenHandler.ReadJsonWebToken(token).Claims.Count();
        }
        catch (ArgumentException exception)
        {
            throw new SecurityTokenException("Token payload is not valid", exception);
        }
    }

    /// <inheritdoc />
    public virtual async Task<string> RefreshTokenAsync(string token, bool validateLifetime, DateTime? absoluteExpiration = null, CancellationToken cancellationToken = default)
    {
        var principal = await ValidateTokenAsync(token, validateLifetime, cancellationToken);
        var claims = (principal.Identity as ClaimsIdentity)!.Claims.ToList();

        var userName = claims.First(c => c.Type == JwtBearerSettings.NameClaimType).Value;
        var issuer = claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Iss)?.Value;
        var audience = claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Aud)?.Value;

        var newToken = await CreateTokenAsync(userName, claims, issuer, audience, absoluteExpiration);
        return newToken;
    }
}