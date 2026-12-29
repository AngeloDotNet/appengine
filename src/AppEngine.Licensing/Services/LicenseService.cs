namespace AppEngine.Licensing.Services;

internal sealed class LicenseService<TDbContext>(TDbContext context, LicenseResolver resolver) : ILicenseService
    where TDbContext : DbContext
{
    public async Task<IReadOnlySet<string>> GetFeaturesAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!resolver.TryGetUser(user, out var userId, out var tenantId))
        {
            return new HashSet<string>();
        }

        var plans = (await resolver.GetActiveAsync(context, userId, tenantId, cancellationToken))
            .Select(license => license.PlanCode).Distinct().ToArray();
        var features = await context.Set<PlanFeature>().AsNoTracking()
            .Where(feature => plans.Contains(feature.PlanCode))
            .Select(feature => feature.Feature)
            .ToListAsync(cancellationToken);

        return features.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<bool> HasFeatureAsync(ClaimsPrincipal user, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(feature);

        return (await GetFeaturesAsync(user, cancellationToken)).Contains(feature);
    }
}
