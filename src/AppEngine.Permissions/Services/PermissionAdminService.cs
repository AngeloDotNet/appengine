namespace AppEngine.Permissions.Services;

internal sealed class PermissionAdminService<TDbContext>(
    IServiceProvider services,
    IServiceScopeFactory scopes,
    IFusionCacheProvider caches,
    IPermissionDatabaseKey databaseKey,
    PermissionContextRegistration<TDbContext> registration) : IPermissionAdminService
    where TDbContext : DbContext
{
    private readonly IFusionCache cache = caches.GetCache(DependencyInjection.ServiceCollectionExtensions.CacheName);

    public async Task<Result<PaginatedList<PermissionResponse>>> GetPermissionsAsync(int pageNumber = 1, int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPage(pageNumber, pageSize))
        {
            return Result<PaginatedList<PermissionResponse>>.Fail(FailureReasons.ClientError, [PagingError()]);
        }

        await using var session = OpenSession();
        var permissions = session.Context.Set<PermissionDefinition>().AsNoTracking();
        var total = await permissions.CountAsync(cancellationToken);
        var items = await permissions.OrderBy(permission => permission.Code)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(permission => new PermissionResponse(permission.Code, permission.Description))
            .ToListAsync(cancellationToken);

        return new PaginatedList<PermissionResponse>(items, total, pageNumber - 1, pageSize);
    }

    public async Task<Result> CreatePermissionAsync(string code, string? description = null, CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, PermissionRules.IsValidCode(code), nameof(code), PermissionErrorKeys.Code);
        CheckDescription(errors, description);

        if (errors.Count > 0)
        {
            return Result.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = OpenSession();
        var context = session.Context;

        // Il confronto del database può ignorare le maiuscole: in quel caso il nuovo codice è già occupato
        if (await context.Set<PermissionDefinition>().AnyAsync(permission => permission.Code == code, cancellationToken))
        {
            return Result.Fail(FailureReasons.Conflict);
        }

        context.Add(new PermissionDefinition { Code = code, Description = description });

        return await SaveAsync(session, cancellationToken);
    }

    public async Task<Result> UpdatePermissionAsync(string code, string? description, CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, PermissionRules.IsValidCode(code), nameof(code), PermissionErrorKeys.Code);
        CheckDescription(errors, description);

        if (errors.Count > 0)
        {
            return Result.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = OpenSession();
        var context = session.Context;
        var permission = await FindPermissionAsync(context, code, cancellationToken);

        if (permission is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        permission.Description = description;

        return await SaveAsync(session, cancellationToken);
    }

    public async Task<Result> DeletePermissionAsync(string code, CancellationToken cancellationToken = default)
    {
        if (!PermissionRules.IsValidCode(code))
        {
            return Result.Fail(FailureReasons.ClientError, [new ValidationError(nameof(code), PermissionErrorKeys.Code)]);
        }

        await using var session = OpenSession();
        var context = session.Context;
        var permission = await FindPermissionAsync(context, code, cancellationToken);

        if (permission is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        context.Remove(permission);

        // Le assegnazioni le elimina il database: dalla cache escono tutte le voci che contengono il permesso
        return await SaveAsync(session, cancellationToken, PermissionRules.PermissionTag(code));
    }

    public async Task<Result<PaginatedList<RolePermissionResponse>>> GetRolePermissionsAsync(string roleName, int pageNumber = 1,
        int pageSize = 20, string? tenantFilter = null, CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, PermissionRules.IsValidSubject(roleName), nameof(roleName), PermissionErrorKeys.Role);
        CheckTenant(errors, tenantFilter, nameof(tenantFilter));

        if (!IsValidPage(pageNumber, pageSize))
        {
            errors.Add(PagingError());
        }

        if (errors.Count > 0)
        {
            return Result<PaginatedList<RolePermissionResponse>>.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = OpenSession();
        var rows = await session.Context.Set<RoleAssignment>().AsNoTracking()
            .Where(assignment => assignment.RoleName == roleName)
            .ToListAsync(cancellationToken);

        // Le righe di un soggetto sono poche: il confronto esatto e la pagina si fanno in memoria
        return Page(rows.Where(row => string.Equals(row.RoleName, roleName, StringComparison.Ordinal) && Matches(row.TenantId, tenantFilter))
            .OrderBy(row => row.PermissionCode, StringComparer.Ordinal).ThenBy(row => row.TenantId, StringComparer.Ordinal)
            .Select(row => new RolePermissionResponse(row.PermissionCode, TenantOf(row.TenantId))), pageNumber, pageSize);
    }

    public async Task<Result> GrantToRoleAsync(string roleName, string permissionCode, string? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (CheckAssignment(roleName, nameof(roleName), PermissionErrorKeys.Role, permissionCode, tenantId) is { } invalid)
        {
            return invalid;
        }

        var tenant = tenantId ?? PermissionTenant.Any;

        await using var session = OpenSession();
        var context = session.Context;

        if (await FindPermissionAsync(context, permissionCode, cancellationToken) is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        var (row, other) = await FindRoleRowAsync(context, roleName, permissionCode, tenant, cancellationToken);

        if (other)
        {
            return Result.Fail(FailureReasons.Conflict);
        }

        if (row is null)
        {
            context.Add(new RoleAssignment { RoleName = roleName, PermissionCode = permissionCode, TenantId = tenant });
        }

        return await SaveAsync(session, cancellationToken, PermissionRules.RoleKey(roleName));
    }

    public async Task<Result> RevokeFromRoleAsync(string roleName, string permissionCode, string? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (CheckAssignment(roleName, nameof(roleName), PermissionErrorKeys.Role, permissionCode, tenantId) is { } invalid)
        {
            return invalid;
        }

        await using var session = OpenSession();
        var context = session.Context;
        var (row, _) = await FindRoleRowAsync(context, roleName, permissionCode, tenantId ?? PermissionTenant.Any, cancellationToken);

        if (row is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        context.Remove(row);

        return await SaveAsync(session, cancellationToken, PermissionRules.RoleKey(roleName));
    }

    public async Task<Result<PaginatedList<UserPermissionResponse>>> GetUserPermissionsAsync(string userId, int pageNumber = 1,
        int pageSize = 20, string? tenantFilter = null, CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, PermissionRules.IsValidSubject(userId), nameof(userId), PermissionErrorKeys.User);
        CheckTenant(errors, tenantFilter, nameof(tenantFilter));

        if (!IsValidPage(pageNumber, pageSize))
        {
            errors.Add(PagingError());
        }

        if (errors.Count > 0)
        {
            return Result<PaginatedList<UserPermissionResponse>>.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = OpenSession();
        var rows = await session.Context.Set<UserAssignment>().AsNoTracking()
            .Where(assignment => assignment.UserId == userId)
            .ToListAsync(cancellationToken);

        return Page(rows.Where(row => string.Equals(row.UserId, userId, StringComparison.Ordinal) && Matches(row.TenantId, tenantFilter))
            .OrderBy(row => row.PermissionCode, StringComparer.Ordinal).ThenBy(row => row.TenantId, StringComparer.Ordinal)
            .Select(row => new UserPermissionResponse(row.PermissionCode, TenantOf(row.TenantId), row.IsGranted)), pageNumber, pageSize);
    }

    public Task<Result> GrantToUserAsync(string userId, string permissionCode, string? tenantId = null,
        CancellationToken cancellationToken = default)
        => SetUserAssignmentAsync(userId, permissionCode, tenantId, true, cancellationToken);

    public Task<Result> DenyToUserAsync(string userId, string permissionCode, string? tenantId = null,
        CancellationToken cancellationToken = default)
        => SetUserAssignmentAsync(userId, permissionCode, tenantId, false, cancellationToken);

    public async Task<Result> RemoveFromUserAsync(string userId, string permissionCode, string? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (CheckAssignment(userId, nameof(userId), PermissionErrorKeys.User, permissionCode, tenantId) is { } invalid)
        {
            return invalid;
        }

        await using var session = OpenSession();
        var context = session.Context;
        var (row, _) = await FindUserRowAsync(context, userId, permissionCode, tenantId ?? PermissionTenant.Any, cancellationToken);

        if (row is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        context.Remove(row);

        return await SaveAsync(session, cancellationToken, PermissionRules.UserKey(userId));
    }

    private async Task<Result> SetUserAssignmentAsync(string userId, string permissionCode, string? tenantId, bool isGranted,
        CancellationToken cancellationToken)
    {
        if (CheckAssignment(userId, nameof(userId), PermissionErrorKeys.User, permissionCode, tenantId) is { } invalid)
        {
            return invalid;
        }

        var tenant = tenantId ?? PermissionTenant.Any;

        await using var session = OpenSession();
        var context = session.Context;

        if (await FindPermissionAsync(context, permissionCode, cancellationToken) is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        var (row, other) = await FindUserRowAsync(context, userId, permissionCode, tenant, cancellationToken);

        if (other)
        {
            return Result.Fail(FailureReasons.Conflict);
        }

        if (row is null)
        {
            context.Add(new UserAssignment { UserId = userId, PermissionCode = permissionCode, TenantId = tenant, IsGranted = isGranted });
        }
        else
        {
            row.IsGranted = isGranted;
        }

        return await SaveAsync(session, cancellationToken, PermissionRules.UserKey(userId));
    }

    // Salva e poi toglie le voci di cache; l'annullamento della richiesta non deve fermare la pulizia dopo il commit
    private async Task<Result> SaveAsync(Session session, CancellationToken cancellationToken, params string[] keys)
    {
        try
        {
            await session.Context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            return Result.Fail(FailureReasons.Conflict, exception);
        }

        foreach (var key in keys)
        {
            await cache.RemoveByTagAsync(session.Prefix + key, token: CancellationToken.None);
        }

        return Result.Ok();
    }

    // Un contesto nuovo, per non salvare le modifiche in sospeso di chi chiama, ma sullo stesso database della richiesta
    private Session OpenSession()
    {
        var current = services.GetRequiredService<TDbContext>();
        // Calcolato prima di scrivere: con una chiave non valida la cache non si potrebbe più pulire
        var prefix = PermissionCacheScope.Prefix(databaseKey, current);

        if (CreateFromRequest(current) is { } created)
        {
            return Checked(new Session(created, created, prefix), current);
        }

        var scope = scopes.CreateAsyncScope();

        return Checked(new Session(scope.ServiceProvider.GetRequiredService<TDbContext>(), scope, prefix), current);
    }

    // Costruito con i servizi della richiesta: vede ciò che l'applicazione vi ha scelto, per esempio il tenant
    private TDbContext? CreateFromRequest(TDbContext current)
    {
        // Con una factory (anche con il pool) solo il container sa preparare il contesto: si usa uno scope nuovo
        if (!registration.BuildsByType)
        {
            return null;
        }

        var created = (TDbContext)ActivatorUtilities.CreateInstance(services, current.GetType());

        // Sulla connessione condivisa della richiesta si finirebbe nella transazione di chi chiama
        if (created.Database.IsRelational() && ReferenceEquals(created.Database.GetDbConnection(), current.Database.GetDbConnection()))
        {
            created.Dispose();

            return null;
        }

        return created;
    }

    private Session Checked(Session session, DbContext current)
    {
        // Il modello cambia, per esempio, quando l'applicazione sceglie lo schema in base alla richiesta
        if (PermissionCacheScope.Prefix(databaseKey, session.Context) == session.Prefix
            && ReferenceEquals(session.Context.Model, current.Model))
        {
            return session;
        }

        session.Dispose();

        throw new InvalidOperationException(
            "The permission administration cannot reach the database of the current request: register the DbContext with AddDbContext and choose the connection when it is configured.");
    }

    private sealed record Session(TDbContext Context, IDisposable Owner, string Prefix) : IAsyncDisposable, IDisposable
    {
        public void Dispose() => Owner.Dispose();

        public ValueTask DisposeAsync() => ((IAsyncDisposable)Owner).DisposeAsync();
    }

    // Solo il codice scritto esattamente come nella definizione: così le assegnazioni lo riportano identico
    private static async Task<PermissionDefinition?> FindPermissionAsync(DbContext context, string code, CancellationToken cancellationToken)
    {
        // Tracciata anche se l'applicazione disattiva il tracciamento: altrimenti la modifica non si salva
        var found = await context.Set<PermissionDefinition>().AsTracking().FirstOrDefaultAsync(permission => permission.Code == code, cancellationToken);

        return string.Equals(found?.Code, code, StringComparison.Ordinal) ? found : null;
    }

    // Other: il database ha trovato una riga che differisce solo per maiuscole o spazi finali
    private static async Task<(RoleAssignment? Row, bool Other)> FindRoleRowAsync(DbContext context, string roleName, string code,
        string tenant, CancellationToken cancellationToken)
    {
        var rows = await context.Set<RoleAssignment>()
            .Where(assignment => assignment.RoleName == roleName && assignment.PermissionCode == code && assignment.TenantId == tenant)
            .ToListAsync(cancellationToken);
        var row = rows.Find(found => string.Equals(found.RoleName, roleName, StringComparison.Ordinal)
            && string.Equals(found.PermissionCode, code, StringComparison.Ordinal)
            && string.Equals(found.TenantId, tenant, StringComparison.Ordinal));

        return (row, row is null && rows.Count > 0);
    }

    private static async Task<(UserAssignment? Row, bool Other)> FindUserRowAsync(DbContext context, string userId, string code,
        string tenant, CancellationToken cancellationToken)
    {
        var rows = await context.Set<UserAssignment>().AsTracking()
            .Where(assignment => assignment.UserId == userId && assignment.PermissionCode == code && assignment.TenantId == tenant)
            .ToListAsync(cancellationToken);
        var row = rows.Find(found => string.Equals(found.UserId, userId, StringComparison.Ordinal)
            && string.Equals(found.PermissionCode, code, StringComparison.Ordinal)
            && string.Equals(found.TenantId, tenant, StringComparison.Ordinal));

        return (row, row is null && rows.Count > 0);
    }

    private static Result? CheckAssignment(string subject, string subjectName, string subjectKey, string code, string? tenantId)
    {
        var errors = new List<ValidationError>();
        Check(errors, PermissionRules.IsValidSubject(subject), subjectName, subjectKey);
        Check(errors, PermissionRules.IsValidCode(code), "permissionCode", PermissionErrorKeys.Code);
        CheckTenant(errors, tenantId, nameof(tenantId));

        return errors.Count > 0 ? Result.Fail(FailureReasons.ClientError, errors) : null;
    }

    private static void Check(List<ValidationError> errors, bool isValid, string name, string key)
    {
        if (!isValid)
        {
            errors.Add(new ValidationError(name, key));
        }
    }

    // Una stringa vuota non vale "tutti i tenant": quello si chiede solo con null
    private static void CheckTenant(List<ValidationError> errors, string? tenantId, string name)
        => Check(errors, tenantId is null || PermissionRules.IsValidTenant(tenantId), name, PermissionErrorKeys.Tenant);

    private static bool Matches(string tenantId, string? filter) => filter is null || string.Equals(tenantId, filter, StringComparison.Ordinal);

    private static void CheckDescription(List<ValidationError> errors, string? description)
        => Check(errors, description is null || (description.Length <= PermissionRules.DescriptionLength && !description.Any(char.IsControl)),
            nameof(description), PermissionErrorKeys.Description);

    private static bool IsValidPage(int pageNumber, int pageSize)
        => pageNumber >= 1 && pageSize is >= 1 and <= PermissionRules.MaxPageSize && (long)(pageNumber - 1) * pageSize <= int.MaxValue;

    private static ValidationError PagingError() => new("pageSize", PermissionErrorKeys.Paging);

    private static string? TenantOf(string tenantId) => tenantId == PermissionTenant.Any ? null : tenantId;

    private static PaginatedList<T> Page<T>(IEnumerable<T> all, int pageNumber, int pageSize)
    {
        var items = all.ToList();

        return new PaginatedList<T>([.. items.Skip((pageNumber - 1) * pageSize).Take(pageSize)], items.Count, pageNumber - 1, pageSize);
    }
}
