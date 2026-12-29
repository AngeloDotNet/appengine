namespace AppEngine.Permissions.Services;

internal sealed class ClaimsPermissionTenantReader(IOptions<PermissionOptions> options) : IPermissionTenantReader
{
    // Nomi che ASP.NET Core sostituisce leggendo il token (MapInboundClaims, attivo di default) e che possono indicare un tenant
    private static readonly Dictionary<string, string> RenamedClaims = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tid"] = "http://schemas.microsoft.com/identity/claims/tenantid",
        ["idp"] = "http://schemas.microsoft.com/identity/claims/identityprovider",
        ["group"] = "http://schemas.xmlsoap.org/claims/Group",
        ["groupsid"] = "http://schemas.microsoft.com/ws/2008/06/identity/claims/groupsid"
    };

    public bool TryGetTenant(ClaimsPrincipal user, out string? tenantId)
    {
        var type = options.Value.TenantClaimType;

        if (!ClaimValues.TryReadSingle(user, type, out tenantId))
        {
            return false;
        }

        if (!RenamedClaims.TryGetValue(type, out var renamedType))
        {
            return true;
        }

        // Valori diversi sotto i due nomi: non si sa quale tenant sia quello giusto
        if (!ClaimValues.TryReadSingle(user, renamedType, out var renamed)
            || (tenantId is not null && renamed is not null && !string.Equals(tenantId, renamed, StringComparison.Ordinal)))
        {
            return false;
        }

        tenantId ??= renamed;
        return true;
    }
}
