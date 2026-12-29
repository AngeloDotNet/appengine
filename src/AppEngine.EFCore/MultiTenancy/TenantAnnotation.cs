namespace AppEngine.EFCore.MultiTenancy;

// Segna nel modello la proprietà TenantId delle entità filtrate
internal static class TenantAnnotation
{
    public const string Name = "AppEngine:Tenant";
}
