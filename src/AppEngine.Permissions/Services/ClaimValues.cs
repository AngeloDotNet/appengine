namespace AppEngine.Permissions.Services;

internal static class ClaimValues
{
    // Falso se il claim è ripetuto con valori diversi; vero con null se non c'è
    public static bool TryReadSingle(ClaimsPrincipal user, string type, out string? value)
    {
        value = null;

        foreach (var claim in user.Identities.Where(identity => identity.IsAuthenticated).SelectMany(identity => identity.FindAll(type)))
        {
            if (value is not null && !string.Equals(value, claim.Value, StringComparison.Ordinal))
            {
                return false;
            }

            value = claim.Value;
        }

        return true;
    }
}
