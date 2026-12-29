namespace AppEngine.Permissions.Authorization;

/// <summary>
/// Requires a permission on a controller, an action or an endpoint.
/// </summary>
/// <remarks>
/// The default authorization policy applies too, so an anonymous request is challenged.
/// When more than one permission is required, the user needs all of them.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    /// <summary>
    /// Initializes the attribute.
    /// </summary>
    /// <param name="permissionCode">The code of the required permission.</param>
    /// <exception cref="ArgumentException">The code is <see langword="null"/>, empty or blank.</exception>
    public RequirePermissionAttribute(string permissionCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionCode);

        PermissionCode = permissionCode;
    }

    /// <summary>
    /// Gets the code of the required permission.
    /// </summary>
    public string PermissionCode { get; }

    /// <summary>
    /// Returns the requirement evaluated by the authorization: the attribute itself.
    /// </summary>
    /// <returns>The requirements of the attribute.</returns>
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}
