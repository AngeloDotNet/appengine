namespace AppEngine.Licensing;

/// <summary>
/// Adds the licensing tables to the model of a <see cref="DbContext"/>.
/// </summary>
public static class LicensingModelBuilderExtensions
{
    internal const int CodeLength = 128;
    internal const int SubjectLength = 128;
    internal const int TenantLength = 64;

    extension(ModelBuilder modelBuilder)
    {
        /// <summary>
        /// Adds the tables of plans, licenses, seats and consumption.
        /// </summary>
        /// <param name="schema">The schema of the tables; the default one when <see langword="null"/>.</param>
        /// <returns>The same model builder.</returns>
        public ModelBuilder AddLicensing(string? schema = null)
        {
            ArgumentNullException.ThrowIfNull(modelBuilder);

            modelBuilder.Entity<LicensePlan>(plan =>
            {
                plan.ToTable("LicensePlans", schema);
                plan.HasKey(p => p.Code);
                plan.Property(p => p.Code).HasMaxLength(CodeLength);
                plan.HasMany(p => p.Features).WithOne().HasForeignKey(f => f.PlanCode).OnDelete(DeleteBehavior.Cascade);
                plan.HasMany(p => p.Quotas).WithOne().HasForeignKey(q => q.PlanCode).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PlanFeature>(feature =>
            {
                feature.ToTable("LicensePlanFeatures", schema);
                feature.HasKey(f => new { f.PlanCode, f.Feature });
                feature.Property(f => f.Feature).HasMaxLength(CodeLength);
            });

            modelBuilder.Entity<PlanQuota>(quota =>
            {
                quota.ToTable("LicensePlanQuotas", schema);
                quota.HasKey(q => new { q.PlanCode, q.Quota });
                quota.Property(q => q.Quota).HasMaxLength(CodeLength);
            });

            modelBuilder.Entity<License>(license =>
            {
                license.ToTable("Licenses", schema);
                license.Property(l => l.TenantId).HasMaxLength(TenantLength);
                license.Property(l => l.UserId).HasMaxLength(SubjectLength);
                license.HasOne<LicensePlan>().WithMany().HasForeignKey(l => l.PlanCode).OnDelete(DeleteBehavior.Restrict);
                license.HasIndex(l => l.TenantId);
                license.HasIndex(l => l.UserId);
            });

            modelBuilder.Entity<LicenseSeat>(seat =>
            {
                seat.ToTable("LicenseSeats", schema);
                seat.HasKey(s => new { s.LicenseId, s.UserId });
                seat.Property(s => s.UserId).HasMaxLength(SubjectLength);
                seat.HasOne<License>().WithMany().HasForeignKey(s => s.LicenseId).OnDelete(DeleteBehavior.Cascade);
                seat.HasIndex(s => s.UserId);
            });

            modelBuilder.Entity<QuotaUsage>(usage =>
            {
                usage.ToTable("LicenseQuotaUsage", schema);
                usage.HasKey(u => new { u.LicenseId, u.Quota, u.UserId, u.Period });
                usage.Property(u => u.Quota).HasMaxLength(CodeLength);
                usage.Property(u => u.UserId).HasMaxLength(SubjectLength);
                usage.Property(u => u.Period).HasMaxLength(10);
                usage.HasOne<License>().WithMany().HasForeignKey(u => u.LicenseId).OnDelete(DeleteBehavior.Cascade);
            });

            return modelBuilder;
        }
    }
}
