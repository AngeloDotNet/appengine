namespace AppEngine.Permissions.Services;

internal sealed class PermissionService<TDbContext>(
    TDbContext context,
    IFusionCacheProvider caches,
    IPermissionTenantReader tenantReader,
    IPermissionDatabaseKey databaseKey,
    IOptions<PermissionOptions> options) : IPermissionService
    where TDbContext : DbContext
{
    private const string DefaultUserIdClaimType = "sub";

    private readonly IFusionCache cache = caches.GetCache(DependencyInjection.ServiceCollectionExtensions.CacheName);

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var granted = new HashSet<string>(StringComparer.Ordinal);

        if (!TryGetUserId(user, out var userId) || !TryGetTenant(user, out var tenantId))
        {
            return granted;
        }

        var roles = user.Identities
            .Where(identity => identity.IsAuthenticated)
            .SelectMany(identity => identity.FindAll(identity.RoleClaimType))
            .Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal);

        // Un nome più lungo della colonna non può avere assegnazioni: non occupa spazio in cache
        foreach (var role in roles.Where(PermissionRules.IsValidSubject))
        {
            var assignments = await GetRoleAssignmentsAsync(role, cancellationToken);
            granted.UnionWith(assignments.Where(assignment => AppliesTo(assignment, tenantId)).Select(assignment => assignment.PermissionCode));
        }

        var own = (await GetUserAssignmentsAsync(userId, cancellationToken)).Where(assignment => AppliesTo(assignment, tenantId)).ToList();
        granted.UnionWith(own.Where(assignment => assignment.IsGranted).Select(assignment => assignment.PermissionCode));
        // Le negazioni per ultime: prevalgono su ogni concessione
        granted.ExceptWith(own.Where(assignment => !assignment.IsGranted).Select(assignment => assignment.PermissionCode));

        return granted;
    }

    public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permissionCode, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionCode);

        return (await GetPermissionsAsync(user, cancellationToken)).Contains(permissionCode);
    }

    private bool TryGetUserId(ClaimsPrincipal user, [NotNullWhen(true)] out string? userId)
    {
        var type = options.Value.UserIdClaimType;

        if (!ClaimValues.TryReadSingle(user, type, out userId))
        {
            return false;
        }

        if (userId is null && type == DefaultUserIdClaimType && !ClaimValues.TryReadSingle(user, ClaimTypes.NameIdentifier, out userId))
        {
            return false;
        }

        return PermissionRules.IsValidSubject(userId);
    }

    private bool TryGetTenant(ClaimsPrincipal user, out string? tenantId)
        => tenantReader.TryGetTenant(user, out tenantId)
            && (tenantId is null || PermissionRules.IsValidTenant(tenantId));

    private static bool AppliesTo(CachedAssignment assignment, string? tenantId)
        => assignment.TenantId == PermissionTenant.Any || string.Equals(assignment.TenantId, tenantId, StringComparison.Ordinal);

    // Si mettono in cache tutte le assegnazioni di un soggetto, di ogni tenant: una revoca deve togliere una sola chiave
    private ValueTask<CachedAssignment[]> GetRoleAssignmentsAsync(string role, CancellationToken cancellationToken)
        => GetOrReadAsync(PermissionRules.RoleKey(role), async token =>
        {
            var rows = await context.Set<RoleAssignment>().AsNoTracking()
                .Where(assignment => assignment.RoleName == role)
                .ToListAsync(token);

            // Il confronto del database può ignorare maiuscole e spazi finali: si ripete in modo esatto
            return [.. rows
                .Where(row => string.Equals(row.RoleName, role, StringComparison.Ordinal))
                .Select(row => new CachedAssignment(row.PermissionCode, row.TenantId, true))];
        }, cancellationToken);

    private ValueTask<CachedAssignment[]> GetUserAssignmentsAsync(string userId, CancellationToken cancellationToken)
        => GetOrReadAsync(PermissionRules.UserKey(userId), async token =>
        {
            var rows = await context.Set<UserAssignment>().AsNoTracking()
                .Where(assignment => assignment.UserId == userId)
                .ToListAsync(token);

            return [.. rows
                .Where(row => string.Equals(row.UserId, userId, StringComparison.Ordinal))
                .Select(row => new CachedAssignment(row.PermissionCode, row.TenantId, row.IsGranted))];
        }, cancellationToken);

    private ValueTask<CachedAssignment[]> GetOrReadAsync(
        string key,
        Func<CancellationToken, Task<CachedAssignment[]>> read,
        CancellationToken cancellationToken)
    {
        // Chiavi e tag portano il database: la risposta di un tenant non vale per un altro
        var prefix = PermissionCacheScope.Prefix(databaseKey, context);
        var scopedKey = prefix + key;

        return cache.GetOrSetAsync<CachedAssignment[]>(
            scopedKey,
            async (factory, token) =>
            {
                var assignments = await read(token);
                // I permessi letti diventano tag: eliminandone uno si scartano tutte le voci che lo contengono
                factory.Tags = [scopedKey, .. assignments.Select(assignment => prefix + PermissionRules.PermissionTag(assignment.PermissionCode)).Distinct()];
                return assignments;
            },
            // La lettura usa il DbContext della richiesta: non può girare in background, né dopo un tempo limite
            // né per il rinnovo anticipato
            entry =>
            {
                entry.AllowTimedOutFactoryBackgroundCompletion = false;
                entry.EagerRefreshThreshold = null;
            },
            // Una revoca toglie il tag, non solo la chiave: così scarta anche il risultato di una lettura iniziata prima
            tags: [scopedKey],
            token: cancellationToken);
    }
}
