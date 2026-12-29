namespace AppEngine.Auth.Keycloak;

internal static class KeycloakRoles
{
    // Keycloak mette i ruoli in oggetti JSON: realm_access.roles e resource_access.<client>.roles
    public static void AddTo(ClaimsIdentity identity, string clientId)
    {
        var roles = Read(identity.FindFirst("realm_access")?.Value)
            .Concat(Read(identity.FindFirst("resource_access")?.Value, clientId))
            .Distinct()
            .ToList();

        identity.AddClaims(roles.Select(role => new Claim(identity.RoleClaimType, role)));
    }

    private static List<string> Read(string? json, string? property = null)
    {
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var element = document.RootElement;

            if (property is not null && !TryGet(element, property, out element))
            {
                return [];
            }

            if (!TryGet(element, "roles", out var roles) || roles.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return [.. roles.EnumerateArray()
                .Where(role => role.ValueKind == JsonValueKind.String)
                .Select(role => role.GetString()!)];
        }
        catch (JsonException)
        {
            // Un claim che non è JSON non assegna ruoli
            return [];
        }
    }

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        value = default;

        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value);
    }
}
