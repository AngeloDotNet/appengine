namespace AppEngine.Permissions.Services;

// Forma in cache di un'assegnazione: serializzabile anche nel livello distribuito
internal sealed record CachedAssignment(string PermissionCode, string TenantId, bool IsGranted);
