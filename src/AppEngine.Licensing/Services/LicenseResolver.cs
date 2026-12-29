namespace AppEngine.Licensing.Services;

// Quali licenze valgono per un utente in questo momento
internal sealed class LicenseResolver(ILicenseTenantReader tenantReader, IOptions<LicensingOptions> options, TimeProvider time)
{
    private const string DefaultUserIdClaimType = "sub";

    public bool TryGetUser(ClaimsPrincipal user, out string userId, out string? tenantId)
    {
        tenantId = null;
        var type = options.Value.UserIdClaimType;
        userId = "";

        if (!ClaimValues.TryReadSingle(user, type, out var id)
            || (id is null && type == DefaultUserIdClaimType && !ClaimValues.TryReadSingle(user, ClaimTypes.NameIdentifier, out id))
            || !LicensingRules.IsValidSubject(id))
        {
            return false;
        }

        userId = id!;

        return tenantReader.TryGetTenant(user, out tenantId) && (tenantId is null || LicensingRules.IsValidTenant(tenantId));
    }

    // Le licenze valide: prima quelle dell'organizzazione con un posto assegnato, poi quelle dell'utente; in ogni gruppo la più recente
    public async Task<List<License>> GetActiveAsync(DbContext context, string userId, string? tenantId, CancellationToken cancellationToken)
    {
        var organization = new List<License>();

        if (tenantId is not null)
        {
            var seated = await context.Set<License>().AsNoTracking()
                .Join(context.Set<LicenseSeat>().Where(seat => seat.UserId == userId), license => license.Id, seat => seat.LicenseId,
                    (license, seat) => new { license, seat.UserId })
                .Where(row => row.license.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            // Il confronto del database può ignorare maiuscole e spazi finali: si ripete in modo esatto
            organization = [.. seated
                .Where(row => string.Equals(row.UserId, userId, StringComparison.Ordinal)
                    && string.Equals(row.license.TenantId, tenantId, StringComparison.Ordinal))
                .Select(row => row.license)];
        }

        var own = await context.Set<License>().AsNoTracking()
            .Where(license => license.UserId == userId)
            .ToListAsync(cancellationToken);
        var now = time.GetUtcNow();

        // Le date si confrontano in memoria: non tutti i provider sanno farlo con DateTimeOffset
        return [.. Active(organization, now), .. Active(own.Where(license => string.Equals(license.UserId, userId, StringComparison.Ordinal)), now)];
    }

    private static IEnumerable<License> Active(IEnumerable<License> licenses, DateTimeOffset now)
        => licenses.Where(license => license.ValidFrom <= now && (license.ValidTo is null || now < license.ValidTo))
            .OrderByDescending(license => license.ValidFrom)
            .ThenBy(license => license.Id);
}
