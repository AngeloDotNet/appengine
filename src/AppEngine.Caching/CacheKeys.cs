namespace AppEngine.Caching;

/// <summary>
/// Composes the cache keys of data that depends on the tenant or on the user.
/// </summary>
/// <remarks>
/// The identifiers cannot contain <c>:</c>, so two different owners never produce the same key, whatever the key is.
/// The exception messages never include the identifiers.
/// </remarks>
public static class CacheKeys
{
    /// <summary>
    /// The maximum length of a tenant or user identifier.
    /// </summary>
    public const int MaxIdentifierLength = 256;

    /// <summary>
    /// Composes the key of data that belongs to a tenant.
    /// </summary>
    /// <param name="tenantId">The tenant identifier, taken from a trusted source.</param>
    /// <param name="key">The logical key.</param>
    /// <returns>The key, in the form <c>t:{tenantId}:k:{key}</c>.</returns>
    /// <exception cref="ArgumentException">An argument is blank, or the identifier is not valid.</exception>
    public static string ForTenant(string tenantId, string key)
        => $"t:{Identifier(tenantId)}:k:{Key(key)}";

    /// <summary>
    /// Composes the key of data that belongs to a user, in an application without tenants.
    /// </summary>
    /// <param name="userId">The user identifier, taken from a trusted source.</param>
    /// <param name="key">The logical key.</param>
    /// <returns>The key, in the form <c>u:{userId}:k:{key}</c>.</returns>
    /// <exception cref="ArgumentException">An argument is blank, or the identifier is not valid.</exception>
    public static string ForUser(string userId, string key)
        => $"u:{Identifier(userId)}:k:{Key(key)}";

    /// <summary>
    /// Composes the key of data that belongs to a user of a tenant.
    /// </summary>
    /// <param name="tenantId">The tenant identifier, taken from a trusted source.</param>
    /// <param name="userId">The user identifier, taken from a trusted source.</param>
    /// <param name="key">The logical key.</param>
    /// <returns>The key, in the form <c>t:{tenantId}:u:{userId}:k:{key}</c>.</returns>
    /// <exception cref="ArgumentException">An argument is blank, or an identifier is not valid.</exception>
    public static string ForTenantUser(string tenantId, string userId, string key)
        => $"t:{Identifier(tenantId)}:u:{Identifier(userId)}:k:{Key(key)}";

    private static string Identifier(string value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);

        return value.Length <= MaxIdentifierLength && !value.Any(c => c == ':' || char.IsControl(c))
            ? value
            : throw new ArgumentException("The identifier is too long or contains characters that are not allowed.", name);
    }

    private static string Key(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return key;
    }
}
