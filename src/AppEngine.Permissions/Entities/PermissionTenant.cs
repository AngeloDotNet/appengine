namespace AppEngine.Permissions.Entities;

/// <summary>
/// Values with a special meaning for the tenant of an assignment.
/// </summary>
public static class PermissionTenant
{
    /// <summary>
    /// The assignment is valid in every tenant, and also without multi-tenancy.
    /// </summary>
    // Stringa vuota e non null: il tenant fa parte della chiave primaria, che non ammette valori nulli
    public const string Any = "";
}
