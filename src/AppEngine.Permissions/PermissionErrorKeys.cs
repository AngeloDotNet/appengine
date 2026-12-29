namespace AppEngine.Permissions;

/// <summary>
/// Translation keys of the errors of the permissions.
/// </summary>
public static class PermissionErrorKeys
{
    /// <summary>The permission code is missing, too long or contains characters that are not allowed.</summary>
    public const string Code = "ERROR_PERMISSION_CODE_INVALID";

    /// <summary>The description is too long or contains control characters.</summary>
    public const string Description = "ERROR_PERMISSION_DESCRIPTION_INVALID";

    /// <summary>The role name is missing, too long or contains control characters.</summary>
    public const string Role = "ERROR_PERMISSION_ROLE_INVALID";

    /// <summary>The user identifier is missing, too long or contains control characters.</summary>
    public const string User = "ERROR_PERMISSION_USER_INVALID";

    /// <summary>The tenant is blank, too long or contains control characters.</summary>
    public const string Tenant = "ERROR_PERMISSION_TENANT_INVALID";

    /// <summary>The page number or the page size is out of range.</summary>
    public const string Paging = "ERROR_PERMISSION_PAGING_INVALID";

    /// <summary>It is not stated whether the permission is granted or denied.</summary>
    public const string IsGranted = "ERROR_PERMISSION_GRANT_REQUIRED";

    /// <summary>The permission protects the administration endpoints and cannot be deleted through them.</summary>
    public const string Protected = "ERROR_PERMISSION_PROTECTED";

    /// <summary>The user lacks the permission required by a SignalR hub method.</summary>
    public const string Denied = "ERROR_PERMISSION_DENIED";
}
