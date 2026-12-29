namespace AppEngine.Permissions.Endpoints;

/// <summary>
/// Optional endpoints that administer the permissions.
/// </summary>
public static class PermissionAdminEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        /// <summary>
        /// Maps the administration endpoints, all protected by one permission.
        /// </summary>
        /// <param name="routePrefix">The base path, for example <c>/api/v1/permissions</c>.</param>
        /// <param name="permissionCode">The permission required by every endpoint.</param>
        /// <returns>The group of the endpoints.</returns>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>GET</c> and <c>POST /definitions</c>, <c>PUT</c> and <c>DELETE /definitions/{code}</c>.</description></item>
        /// <item><description><c>GET</c>, <c>PUT</c> and <c>DELETE /roles</c>.</description></item>
        /// <item><description><c>GET</c>, <c>PUT</c> and <c>DELETE /users</c>.</description></item>
        /// </list>
        /// A caller with a tenant reads and changes only the assignments of that tenant and cannot change the permissions.
        /// The required permission cannot be deleted through these endpoints.
        /// </remarks>
        /// <exception cref="ArgumentException">The prefix is blank or the code is not a valid permission code.</exception>
        public RouteGroupBuilder MapPermissionAdminEndpoints(string routePrefix, string permissionCode)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentException.ThrowIfNullOrWhiteSpace(routePrefix);

            if (!PermissionRules.IsValidCode(permissionCode))
            {
                throw new ArgumentException("The permission code is not valid.", nameof(permissionCode));
            }

            var group = app.MapGroup(routePrefix).WithTags("Permissions").RequirePermission(permissionCode);

            MapDefinitions(group, permissionCode);
            MapRoles(group);
            MapUsers(group);

            return group;
        }
    }

    private static void MapDefinitions(RouteGroupBuilder group, string requiredCode)
    {
        group.MapGet("/definitions", async (int? pageNumber, int? pageSize, IPermissionAdminService admin, HttpContext http) =>
            (await admin.GetPermissionsAsync(pageNumber ?? 1, pageSize ?? PermissionRules.DefaultPageSize, http.RequestAborted))
                .ToApiResponse(http));

        group.MapPost("/definitions", async (CreatePermissionRequest request, IPermissionAdminService admin, HttpContext http) =>
            HasTenant(http)
                ? Forbidden()
                : (await admin.CreatePermissionAsync(request.Code!, request.Description, http.RequestAborted))
                    .ToApiResponse(http, StatusCodes.Status201Created));

        group.MapPut("/definitions/{code}", async (string code, UpdatePermissionRequest request, IPermissionAdminService admin, HttpContext http) =>
            HasTenant(http)
                ? Forbidden()
                : (await admin.UpdatePermissionAsync(code, request.Description, http.RequestAborted)).ToApiResponse(http));

        group.MapDelete("/definitions/{code}", async (string code, IPermissionAdminService admin, HttpContext http) =>
        {
            if (HasTenant(http))
            {
                return Forbidden();
            }

            // Eliminarlo toglierebbe a tutti l'accesso a questi endpoint
            return string.Equals(code, requiredCode, StringComparison.Ordinal)
                ? TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: PermissionErrorKeys.Protected)
                : (await admin.DeletePermissionAsync(code, http.RequestAborted)).ToApiResponse(http);
        });
    }

    private static void MapRoles(RouteGroupBuilder group)
    {
        group.MapGet("/roles", async (string? roleName, int? pageNumber, int? pageSize, IPermissionAdminService admin, HttpContext http) =>
            TryGetTenant(http, out var tenant)
                ? (await admin.GetRolePermissionsAsync(roleName!, pageNumber ?? 1, pageSize ?? PermissionRules.DefaultPageSize,
                    tenant, http.RequestAborted)).ToApiResponse(http)
                : Forbidden());

        group.MapPut("/roles", async (RolePermissionRequest request, IPermissionAdminService admin, HttpContext http) =>
            CanChange(http, request.TenantId)
                ? (await admin.GrantToRoleAsync(request.RoleName!, request.PermissionCode!, request.TenantId, http.RequestAborted))
                    .ToApiResponse(http)
                : Forbidden());

        group.MapDelete("/roles", async (string? roleName, string? permissionCode, string? tenantId, IPermissionAdminService admin,
            HttpContext http) =>
            CanChange(http, tenantId)
                ? (await admin.RevokeFromRoleAsync(roleName!, permissionCode!, tenantId, http.RequestAborted)).ToApiResponse(http)
                : Forbidden());
    }

    private static void MapUsers(RouteGroupBuilder group)
    {
        group.MapGet("/users", async (string? userId, int? pageNumber, int? pageSize, IPermissionAdminService admin, HttpContext http) =>
            TryGetTenant(http, out var tenant)
                ? (await admin.GetUserPermissionsAsync(userId!, pageNumber ?? 1, pageSize ?? PermissionRules.DefaultPageSize,
                    tenant, http.RequestAborted)).ToApiResponse(http)
                : Forbidden());

        group.MapPut("/users", async (UserPermissionRequest request, IPermissionAdminService admin, HttpContext http) =>
        {
            if (!CanChange(http, request.TenantId))
            {
                return Forbidden();
            }

            // Senza un valore esplicito non si indovina tra concessione e negazione
            if (request.IsGranted is not { } isGranted)
            {
                return Result.Fail(FailureReasons.ClientError,
                    [new ValidationError("isGranted", PermissionErrorKeys.IsGranted)]).ToApiResponse(http);
            }

            var result = isGranted
                ? await admin.GrantToUserAsync(request.UserId!, request.PermissionCode!, request.TenantId, http.RequestAborted)
                : await admin.DenyToUserAsync(request.UserId!, request.PermissionCode!, request.TenantId, http.RequestAborted);

            return result.ToApiResponse(http);
        });

        group.MapDelete("/users", async (string? userId, string? permissionCode, string? tenantId, IPermissionAdminService admin,
            HttpContext http) =>
            CanChange(http, tenantId)
                ? (await admin.RemoveFromUserAsync(userId!, permissionCode!, tenantId, http.RequestAborted)).ToApiResponse(http)
                : Forbidden());
    }

    // Falso se il tenant del chiamante non si può stabilire; l'autorizzazione lo ha già negato, ma qui non si presume
    private static bool TryGetTenant(HttpContext http, out string? tenantId)
        => http.RequestServices.GetRequiredService<IPermissionTenantReader>().TryGetTenant(http.User, out tenantId);

    private static bool HasTenant(HttpContext http) => !TryGetTenant(http, out var tenantId) || tenantId is not null;

    // Chi ha un tenant cambia solo le assegnazioni di quel tenant; "tutti i tenant" (null) non è il suo
    private static bool CanChange(HttpContext http, string? requestedTenant)
        => TryGetTenant(http, out var tenantId)
            && (tenantId is null || string.Equals(tenantId, requestedTenant, StringComparison.Ordinal));

    private static ProblemHttpResult Forbidden() => TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden, title: ErrorKeys.Forbidden);
}
