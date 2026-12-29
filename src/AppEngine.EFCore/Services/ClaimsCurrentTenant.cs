namespace AppEngine.EFCore.Services;

/// <summary>
/// Resolves the current tenant from a claim of the authenticated user of the HTTP context.
/// There is no tenant outside a request, for an anonymous user, and when the claim is missing, repeated, not convertible
/// or equal to the default value of <typeparamref name="TTenantId"/>.
/// </summary>
/// <typeparam name="TTenantId">The tenant identifier type.</typeparam>
/// <param name="httpContextAccessor">Gives access to the current user.</param>
/// <param name="options">Provides the claim type.</param>
public sealed class ClaimsCurrentTenant<TTenantId>(IHttpContextAccessor httpContextAccessor, IOptions<TenantOptions> options)
    : ICurrentTenant<TTenantId> where TTenantId : IEquatable<TTenantId>, IParsable<TTenantId>
{
    /// <inheritdoc />
    public bool HasTenant => TryResolve(out _);

    /// <inheritdoc />
    public TTenantId? TenantId => TryResolve(out var tenantId) ? tenantId : default;

    // Si legge ogni volta: l'utente della richiesta può essere impostato dopo la creazione del servizio
    private bool TryResolve(out TTenantId? tenantId)
    {
        tenantId = default;
        var user = httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        // Più valori sarebbero ambigui: si nega invece di sceglierne uno
        var claims = user.FindAll(options.Value.ClaimType).Take(2).ToArray();

        if (claims.Length != 1 || string.IsNullOrWhiteSpace(claims[0].Value)
            || !TTenantId.TryParse(claims[0].Value, CultureInfo.InvariantCulture, out var parsed)
            || EqualityComparer<TTenantId>.Default.Equals(parsed, default))
        {
            return false;
        }

        tenantId = parsed;

        return true;
    }
}
