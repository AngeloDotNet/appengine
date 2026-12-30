namespace AppEngine.Licensing.Services;

internal sealed class QuotaService<TDbContext>(
    IServiceProvider services,
    IServiceScopeFactory scopes,
    LicenseResolver resolver,
    TimeProvider time) : IQuotaService
    where TDbContext : DbContext
{
    public async Task<QuotaResult> ConsumeAsync(ClaimsPrincipal user, string quota, long amount = 1, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrWhiteSpace(quota);
        ArgumentOutOfRangeException.ThrowIfLessThan(amount, 1);

        if (!resolver.TryGetUser(user, out var userId, out var tenantId))
        {
            return new QuotaResult(QuotaStatus.NotIncluded);
        }

        await using var session = LicensingSession<TDbContext>.Open(services, scopes);
        var context = session.Context;

        foreach (var license in await resolver.GetActiveAsync(context, userId, tenantId, cancellationToken))
        {
            var definition = await context.Set<PlanQuota>().AsNoTracking()
                .FirstOrDefaultAsync(row => row.PlanCode == license.PlanCode && row.Quota == quota, cancellationToken);

            if (definition is null || !string.Equals(definition.Quota, quota, StringComparison.Ordinal))
            {
                continue;
            }

            var period = PeriodKey(definition.Period, time.GetUtcNow());
            var cappedUser = license.TenantId.Length > 0 && definition.UserLimit is not null ? userId : null;
            var receipt = new QuotaReceipt(license.Id, definition.Quota, cappedUser, period, amount);

            // Le righe si creano prima della transazione: su PostgreSQL un inserimento fallito la annullerebbe
            await EnsureRowAsync(context, receipt, "", cancellationToken);

            if (cappedUser is not null)
            {
                await EnsureRowAsync(context, receipt, cappedUser, cancellationToken);
            }

            return await ChargeAsync(context, receipt, definition, cancellationToken)
                ? new QuotaResult(QuotaStatus.Granted, receipt)
                : new QuotaResult(QuotaStatus.Exceeded);
        }

        return new QuotaResult(QuotaStatus.NotIncluded);
    }

    public async Task RefundAsync(QuotaReceipt receipt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        ArgumentOutOfRangeException.ThrowIfLessThan(receipt.Amount, 1);

        await using var session = LicensingSession<TDbContext>.Open(services, scopes);
        var context = session.Context;

        await context.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(token);
            var amount = receipt.Amount;

            await Row(context, receipt, "").Where(usage => usage.Used >= amount)
                .ExecuteUpdateAsync(set => set.SetProperty(usage => usage.Used, usage => usage.Used - amount), token);

            if (receipt.UserId is { } userId)
            {
                await Row(context, receipt, userId).Where(usage => usage.Used >= amount)
                    .ExecuteUpdateAsync(set => set.SetProperty(usage => usage.Used, usage => usage.Used - amount), token);
            }

            await transaction.CommitAsync(token);
        }, cancellationToken);
    }

    // Aggiornamenti condizionati: il database decide, così richieste contemporanee non superano il limite.
    // Sempre prima il totale e poi l'utente, per non creare deadlock.
    private static Task<bool> ChargeAsync(DbContext context, QuotaReceipt receipt, PlanQuota definition, CancellationToken cancellationToken)
        => context.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(token);

            // Uscendo senza commit il rilascio della transazione annulla anche il primo aggiornamento
            if (!await AddAsync(context, receipt, "", definition.Limit, token)
                || (receipt.UserId is { } userId && !await AddAsync(context, receipt, userId, definition.UserLimit!.Value, token)))
            {
                return false;
            }

            await transaction.CommitAsync(token);

            return true;
        }, cancellationToken);

    private static async Task<bool> AddAsync(DbContext context, QuotaReceipt receipt, string userId, long limit, CancellationToken cancellationToken)
    {
        var amount = receipt.Amount;
        var highest = limit - amount;

        return await Row(context, receipt, userId).Where(usage => usage.Used <= highest)
            .ExecuteUpdateAsync(set => set.SetProperty(usage => usage.Used, usage => usage.Used + amount), cancellationToken) == 1;
    }

    private static IQueryable<QuotaUsage> Row(DbContext context, QuotaReceipt receipt, string userId)
        => context.Set<QuotaUsage>().Where(usage => usage.LicenseId == receipt.LicenseId && usage.Quota == receipt.Quota
            && usage.UserId == userId && usage.Period == receipt.Period);

    private static async Task EnsureRowAsync(DbContext context, QuotaReceipt receipt, string userId, CancellationToken cancellationToken)
    {
        if (await Row(context, receipt, userId).AnyAsync(cancellationToken))
        {
            return;
        }

        context.Add(new QuotaUsage { LicenseId = receipt.LicenseId, Quota = receipt.Quota, UserId = userId, Period = receipt.Period });

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            context.ChangeTracker.Clear();

            // Creata nel frattempo da un'altra richiesta: ogni altro errore resta tale
            if (!await Row(context, receipt, userId).AnyAsync(cancellationToken))
            {
                throw;
            }
        }

        context.ChangeTracker.Clear();
    }

    private static string PeriodKey(QuotaPeriod period, DateTimeOffset now) => period switch
    {
        QuotaPeriod.Day => now.UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        QuotaPeriod.Month => now.UtcDateTime.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
        _ => ""
    };
}
