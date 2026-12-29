namespace AppEngine.Permissions.Interfaces;

/// <summary>
/// Administers the permissions and their assignments.
/// </summary>
/// <remarks>
/// No authorization is checked: protect whatever exposes these operations.
/// Every operation uses its own instance of the context of the application, saves at once and then invalidates the cached
/// assignments, so it cannot join a transaction of the caller and a change takes effect immediately.
/// Role names, user identifiers, codes and tenants are case-sensitive. A <see langword="null"/> tenant means every tenant.
/// Invalid values fail with <see cref="FailureReasons.ClientError"/> and a validation error carrying a key of <see cref="PermissionErrorKeys"/>.
/// </remarks>
public interface IPermissionAdminService
{
    /// <summary>
    /// Returns a page of the permissions, ordered by code.
    /// </summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of items in a page, from 1 to 100.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The page.</returns>
    Task<Result<PaginatedList<PermissionResponse>>> GetPermissionsAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a permission.
    /// </summary>
    /// <param name="code">The code: up to 128 ASCII letters, digits and <c>. - _ :</c>, with at least a letter or a digit.</param>
    /// <param name="description">The optional description, up to 512 characters.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see cref="FailureReasons.Conflict"/> when the permission already exists.</returns>
    Task<Result> CreatePermissionAsync(string code, string? description = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the description of a permission.
    /// </summary>
    /// <param name="code">The code of the permission.</param>
    /// <param name="description">The new description, or <see langword="null"/> to remove it.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see cref="FailureReasons.ItemNotFound"/> when the permission does not exist.</returns>
    Task<Result> UpdatePermissionAsync(string code, string? description, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a permission together with all its assignments.
    /// </summary>
    /// <param name="code">The code of the permission.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see cref="FailureReasons.ItemNotFound"/> when the permission does not exist.</returns>
    Task<Result> DeletePermissionAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a page of the permissions granted to a role.
    /// </summary>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of items in a page, from 1 to 100.</param>
    /// <param name="tenantFilter">Only the assignments of this tenant, or <see langword="null"/> for all the assignments.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The page; empty when the role has no assignment.</returns>
    Task<Result<PaginatedList<RolePermissionResponse>>> GetRolePermissionsAsync(string roleName, int pageNumber = 1, int pageSize = 20,
        string? tenantFilter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grants a permission to a role. Granting it again succeeds.
    /// </summary>
    /// <param name="roleName">The name of the role; it is not checked against an identity store.</param>
    /// <param name="permissionCode">The code of an existing permission.</param>
    /// <param name="tenantId">The tenant, or <see langword="null"/> for every tenant.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// <see cref="FailureReasons.ItemNotFound"/> when the permission does not exist;
    /// <see cref="FailureReasons.Conflict"/> when the database already holds an assignment that differs only in case, or on a concurrent change.
    /// </returns>
    Task<Result> GrantToRoleAsync(string roleName, string permissionCode, string? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a grant from a role.
    /// </summary>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="permissionCode">The code of the permission.</param>
    /// <param name="tenantId">The tenant of the assignment to remove, or <see langword="null"/> for the one valid in every tenant.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see cref="FailureReasons.ItemNotFound"/> when there is no such assignment.</returns>
    Task<Result> RevokeFromRoleAsync(string roleName, string permissionCode, string? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a page of the grants and denials of a user.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of items in a page, from 1 to 100.</param>
    /// <param name="tenantFilter">Only the assignments of this tenant, or <see langword="null"/> for all the assignments.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The page; empty when the user has no assignment.</returns>
    Task<Result<PaginatedList<UserPermissionResponse>>> GetUserPermissionsAsync(string userId, int pageNumber = 1, int pageSize = 20,
        string? tenantFilter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grants a permission to a user, replacing a denial in the same tenant.
    /// </summary>
    /// <param name="userId">The identifier of the user, as written in the token.</param>
    /// <param name="permissionCode">The code of an existing permission.</param>
    /// <param name="tenantId">The tenant, or <see langword="null"/> for every tenant.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The same failures of <see cref="GrantToRoleAsync"/>.</returns>
    Task<Result> GrantToUserAsync(string userId, string permissionCode, string? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Denies a permission to a user, replacing a grant in the same tenant. The denial wins over every grant.
    /// </summary>
    /// <param name="userId">The identifier of the user, as written in the token.</param>
    /// <param name="permissionCode">The code of an existing permission.</param>
    /// <param name="tenantId">The tenant, or <see langword="null"/> for every tenant.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The same failures of <see cref="GrantToRoleAsync"/>.</returns>
    Task<Result> DenyToUserAsync(string userId, string permissionCode, string? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a grant or a denial from a user.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="permissionCode">The code of the permission.</param>
    /// <param name="tenantId">The tenant of the assignment to remove, or <see langword="null"/> for the one valid in every tenant.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see cref="FailureReasons.ItemNotFound"/> when there is no such assignment.</returns>
    Task<Result> RemoveFromUserAsync(string userId, string permissionCode, string? tenantId = null, CancellationToken cancellationToken = default);
}
