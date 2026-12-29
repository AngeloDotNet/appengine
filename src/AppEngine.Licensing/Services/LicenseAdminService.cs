namespace AppEngine.Licensing.Services;

internal sealed class LicenseAdminService<TDbContext>(IServiceProvider services, IServiceScopeFactory scopes) : ILicenseAdminService
    where TDbContext : DbContext
{
    public async Task<Result> SavePlanAsync(string code, IReadOnlyCollection<string> features,
        IReadOnlyCollection<PlanQuotaRequest>? quotas = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(features);
        quotas ??= [];
        var errors = new List<ValidationError>();
        Check(errors, LicensingRules.IsValidCode(code), nameof(code), LicensingErrorKeys.Code);
        Check(errors, features.All(LicensingRules.IsValidCode), nameof(features), LicensingErrorKeys.Code);
        Check(errors, quotas.All(quota => LicensingRules.IsValidCode(quota.Quota)), nameof(quotas), LicensingErrorKeys.Code);
        Check(errors, features.Distinct(StringComparer.OrdinalIgnoreCase).Count() == features.Count, nameof(features), LicensingErrorKeys.Limit);
        Check(errors, quotas.Select(quota => quota.Quota).Distinct(StringComparer.OrdinalIgnoreCase).Count() == quotas.Count
            && quotas.All(quota => quota.Limit >= 0 && quota.UserLimit is null or >= 0 && Enum.IsDefined(quota.Period)),
            nameof(quotas), LicensingErrorKeys.Limit);

        if (errors.Count > 0)
        {
            return Result.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = Open();
        var context = session.Context;
        var plan = await FindPlanAsync(context, code, cancellationToken);

        if (plan is null)
        {
            plan = new LicensePlan { Code = code };
            context.Add(plan);
        }

        // Si cambia solo ciò che differisce: togliere e rimettere la stessa chiave non è ammesso dal change tracker
        plan.Features.RemoveAll(feature => !features.Contains(feature.Feature, StringComparer.Ordinal));
        plan.Features.AddRange(features.Except(plan.Features.Select(feature => feature.Feature), StringComparer.Ordinal)
            .Select(feature => new PlanFeature { PlanCode = code, Feature = feature }).ToList());
        plan.Quotas.RemoveAll(row => quotas.All(quota => quota.Quota != row.Quota));

        foreach (var quota in quotas)
        {
            var row = plan.Quotas.Find(found => found.Quota == quota.Quota);

            if (row is null)
            {
                row = new PlanQuota { PlanCode = code, Quota = quota.Quota };
                plan.Quotas.Add(row);
            }

            row.Limit = quota.Limit;
            row.UserLimit = quota.UserLimit;
            row.Period = quota.Period;
        }

        return await SaveAsync(context, cancellationToken);
    }

    public async Task<Result> DeletePlanAsync(string code, CancellationToken cancellationToken = default)
    {
        await using var session = Open();
        var context = session.Context;
        var plan = await FindPlanAsync(context, code, cancellationToken);

        if (plan is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        if (await context.Set<License>().AnyAsync(license => license.PlanCode == code, cancellationToken))
        {
            return Result.Fail(FailureReasons.Conflict);
        }

        context.Remove(plan);

        return await SaveAsync(context, cancellationToken);
    }

    public Task<Result<Guid>> CreateOrganizationLicenseAsync(string planCode, string tenantId, int seats, DateTimeOffset validFrom,
        DateTimeOffset? validTo = null, CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, LicensingRules.IsValidTenant(tenantId), nameof(tenantId), LicensingErrorKeys.Tenant);
        Check(errors, seats > 0, nameof(seats), LicensingErrorKeys.Seats);

        return CreateAsync(new License { PlanCode = planCode, TenantId = tenantId, Seats = seats }, validFrom, validTo, errors, cancellationToken);
    }

    public Task<Result<Guid>> CreateUserLicenseAsync(string planCode, string userId, DateTimeOffset validFrom,
        DateTimeOffset? validTo = null, CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, LicensingRules.IsValidSubject(userId), nameof(userId), LicensingErrorKeys.User);

        return CreateAsync(new License { PlanCode = planCode, UserId = userId }, validFrom, validTo, errors, cancellationToken);
    }

    public async Task<Result> UpdateLicenseAsync(Guid licenseId, DateTimeOffset validFrom, DateTimeOffset? validTo, int? seats = null,
        CancellationToken cancellationToken = default)
    {
        if (validTo <= validFrom)
        {
            return Result.Fail(FailureReasons.ClientError, [new ValidationError(nameof(validTo), LicensingErrorKeys.Validity)]);
        }

        await using var session = Open();
        var context = session.Context;
        var license = await context.Set<License>().AsNoTracking().FirstOrDefaultAsync(found => found.Id == licenseId, cancellationToken);

        if (license is null)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        if (seats is { } count && (license.TenantId.Length == 0 || count < 1 || count < license.SeatsUsed))
        {
            return Result.Fail(FailureReasons.ClientError, [new ValidationError(nameof(seats), LicensingErrorKeys.Seats)]);
        }

        var from = validFrom.ToUniversalTime();
        var to = validTo?.ToUniversalTime();

        // Il controllo dei posti si ripete nell'aggiornamento: nel frattempo ne può essere stato assegnato uno
        var updated = await context.Set<License>()
            .Where(found => found.Id == licenseId && (seats == null || found.SeatsUsed <= seats))
            .ExecuteUpdateAsync(set =>
            {
                set.SetProperty(found => found.ValidFrom, from);
                set.SetProperty(found => found.ValidTo, to);

                if (seats is { } number)
                {
                    set.SetProperty(found => found.Seats, number);
                }
            }, cancellationToken);

        return updated == 1 ? Result.Ok() : Result.Fail(FailureReasons.Conflict);
    }

    public async Task<Result> DeleteLicenseAsync(Guid licenseId, CancellationToken cancellationToken = default)
    {
        await using var session = Open();
        var deleted = await session.Context.Set<License>().Where(license => license.Id == licenseId).ExecuteDeleteAsync(cancellationToken);

        return deleted == 1 ? Result.Ok() : Result.Fail(FailureReasons.ItemNotFound);
    }

    public async Task<Result> AssignSeatAsync(Guid licenseId, string userId, CancellationToken cancellationToken = default)
    {
        if (!LicensingRules.IsValidSubject(userId))
        {
            return Result.Fail(FailureReasons.ClientError, [new ValidationError(nameof(userId), LicensingErrorKeys.User)]);
        }

        await using var session = Open();
        var context = session.Context;
        var license = await context.Set<License>().AsNoTracking().FirstOrDefaultAsync(found => found.Id == licenseId, cancellationToken);

        if (license is null || license.TenantId.Length == 0)
        {
            return Result.Fail(FailureReasons.ItemNotFound);
        }

        var (found, other) = await FindSeatAsync(context, licenseId, userId, cancellationToken);

        if (found || other)
        {
            // L'identificativo di un altro utente, uguale per il database: non si può dare un secondo posto
            return found ? Result.Ok() : Result.Fail(FailureReasons.Conflict);
        }

        try
        {
            var assigned = await context.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
            {
                context.ChangeTracker.Clear();
                await using var transaction = await context.Database.BeginTransactionAsync(token);

                // Il posto si prende con un aggiornamento condizionato: due richieste insieme non superano il numero
                if (await context.Set<License>().Where(found => found.Id == licenseId && found.SeatsUsed < found.Seats)
                    .ExecuteUpdateAsync(set => set.SetProperty(found => found.SeatsUsed, found => found.SeatsUsed + 1), token) == 0)
                {
                    return false;
                }

                context.Add(new LicenseSeat { LicenseId = licenseId, UserId = userId });
                await context.SaveChangesAsync(token);
                await transaction.CommitAsync(token);

                return true;
            }, cancellationToken);

            return assigned ? Result.Ok() : Result.Fail(FailureReasons.Conflict);
        }
        catch (DbUpdateException exception)
        {
            return Result.Fail(FailureReasons.Conflict, exception);
        }
    }

    public async Task<Result> RemoveSeatAsync(Guid licenseId, string userId, CancellationToken cancellationToken = default)
    {
        await using var session = Open();
        var context = session.Context;
        var removed = await context.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(token);

            if (!(await FindSeatAsync(context, licenseId, userId, token)).Found
                || await context.Set<LicenseSeat>().Where(seat => seat.LicenseId == licenseId && seat.UserId == userId)
                .ExecuteDeleteAsync(token) == 0)
            {
                return false;
            }

            await context.Set<License>().Where(license => license.Id == licenseId)
                .ExecuteUpdateAsync(set => set.SetProperty(license => license.SeatsUsed, license => license.SeatsUsed - 1), token);
            await transaction.CommitAsync(token);

            return true;
        }, cancellationToken);

        return removed ? Result.Ok() : Result.Fail(FailureReasons.ItemNotFound);
    }

    public async Task<Result<IReadOnlyList<LicenseResponse>>> GetLicensesAsync(string? tenantId = null, string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<ValidationError>();
        Check(errors, (tenantId is null) != (userId is null), nameof(tenantId), LicensingErrorKeys.Tenant);
        Check(errors, tenantId is null || LicensingRules.IsValidTenant(tenantId), nameof(tenantId), LicensingErrorKeys.Tenant);
        Check(errors, userId is null || LicensingRules.IsValidSubject(userId), nameof(userId), LicensingErrorKeys.User);

        if (errors.Count > 0)
        {
            return Result<IReadOnlyList<LicenseResponse>>.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = Open();
        var query = session.Context.Set<License>().AsNoTracking();
        var rows = await (tenantId is not null ? query.Where(license => license.TenantId == tenantId) : query.Where(license => license.UserId == userId))
            .ToListAsync(cancellationToken);
        // Il confronto del database può ignorare maiuscole e spazi finali: si ripete in modo esatto
        rows.RemoveAll(license => !string.Equals(tenantId is not null ? license.TenantId : license.UserId, tenantId ?? userId, StringComparison.Ordinal));
        LicenseResponse[] licenses = [.. rows.OrderBy(license => license.ValidFrom).Select(license => new LicenseResponse(license.Id,
            license.PlanCode, NullIfEmpty(license.TenantId), NullIfEmpty(license.UserId), license.ValidFrom, license.ValidTo,
            license.Seats, license.SeatsUsed))];

        return licenses;
    }

    public async Task<Result<IReadOnlyList<QuotaUsageResponse>>> GetUsageAsync(Guid licenseId, CancellationToken cancellationToken = default)
    {
        await using var session = Open();

        if (!await session.Context.Set<License>().AnyAsync(license => license.Id == licenseId, cancellationToken))
        {
            return Result<IReadOnlyList<QuotaUsageResponse>>.Fail(FailureReasons.ItemNotFound);
        }

        var rows = await session.Context.Set<QuotaUsage>().AsNoTracking()
            .Where(usage => usage.LicenseId == licenseId)
            .ToListAsync(cancellationToken);
        QuotaUsageResponse[] usage = [.. rows.OrderBy(row => row.Period, StringComparer.Ordinal).ThenBy(row => row.Quota, StringComparer.Ordinal)
            .ThenBy(row => row.UserId, StringComparer.Ordinal)
            .Select(row => new QuotaUsageResponse(row.Quota, NullIfEmpty(row.UserId), row.Period, row.Used))];

        return usage;
    }

    private async Task<Result<Guid>> CreateAsync(License license, DateTimeOffset validFrom, DateTimeOffset? validTo,
        List<ValidationError> errors, CancellationToken cancellationToken)
    {
        Check(errors, LicensingRules.IsValidCode(license.PlanCode), "planCode", LicensingErrorKeys.Code);
        Check(errors, validTo is null || validTo > validFrom, nameof(validTo), LicensingErrorKeys.Validity);

        if (errors.Count > 0)
        {
            return Result<Guid>.Fail(FailureReasons.ClientError, errors);
        }

        await using var session = Open();
        var context = session.Context;

        if (await FindPlanAsync(context, license.PlanCode, cancellationToken) is null)
        {
            return Result<Guid>.Fail(FailureReasons.ItemNotFound);
        }

        license.Id = Guid.CreateVersion7();
        license.ValidFrom = validFrom.ToUniversalTime();
        license.ValidTo = validTo?.ToUniversalTime();
        context.Add(license);
        await context.SaveChangesAsync(cancellationToken);

        return license.Id;
    }

    private LicensingSession<TDbContext> Open() => LicensingSession<TDbContext>.Open(services, scopes);

    // Other: il database ha trovato il posto di un identificativo che differisce solo per maiuscole o spazi finali
    private static async Task<(bool Found, bool Other)> FindSeatAsync(DbContext context, Guid licenseId, string userId,
        CancellationToken cancellationToken)
    {
        var users = await context.Set<LicenseSeat>()
            .Where(seat => seat.LicenseId == licenseId && seat.UserId == userId)
            .Select(seat => seat.UserId)
            .ToListAsync(cancellationToken);
        var found = users.Contains(userId, StringComparer.Ordinal);

        return (found, !found && users.Count > 0);
    }

    private static async Task<LicensePlan?> FindPlanAsync(DbContext context, string code, CancellationToken cancellationToken)
    {
        var plan = await context.Set<LicensePlan>().AsTracking().Include(found => found.Features).Include(found => found.Quotas)
            .FirstOrDefaultAsync(found => found.Code == code, cancellationToken);

        return string.Equals(plan?.Code, code, StringComparison.Ordinal) ? plan : null;
    }

    private static async Task<Result> SaveAsync(DbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            return Result.Fail(FailureReasons.Conflict, exception);
        }

        return Result.Ok();
    }

    private static void Check(List<ValidationError> errors, bool isValid, string name, string key)
    {
        if (!isValid)
        {
            errors.Add(new ValidationError(name, key));
        }
    }

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;
}
