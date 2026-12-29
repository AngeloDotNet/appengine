namespace AppEngine.Permissions.Endpoints;

/// <summary>
/// Extension methods to protect endpoints with permissions.
/// </summary>
public static class PermissionEndpointConventionBuilderExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        /// Requires a permission on an endpoint or a group; call it more than once to require more permissions.
        /// </summary>
        /// <param name="permissionCode">The code of the required permission.</param>
        /// <returns>The same builder.</returns>
        /// <exception cref="ArgumentException">The code is <see langword="null"/>, empty or blank.</exception>
        public TBuilder RequirePermission(string permissionCode)
        {
            ArgumentNullException.ThrowIfNull(builder);

            return builder.RequireAuthorization(new RequirePermissionAttribute(permissionCode));
        }
    }
}
