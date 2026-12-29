namespace AppEngine.Permissions;

/// <summary>
/// Adds the permission tables to the model of a <see cref="DbContext"/>.
/// </summary>
public static class PermissionModelBuilderExtensions
{
    // Lunghezze scelte perché la chiave più lunga stia nel limite di 900 byte delle chiavi cluster di SQL Server
    internal const int CodeLength = 128;
    internal const int SubjectLength = 128;
    internal const int TenantLength = 64;

    extension(ModelBuilder modelBuilder)
    {
        /// <summary>
        /// Adds the entities of the permissions to the model; call it in <c>OnModelCreating</c> and then create the migration.
        /// </summary>
        /// <param name="configure">Optional action that changes the names of the tables and their schema.</param>
        /// <returns>The same model builder.</returns>
        public ModelBuilder AddPermissions(Action<PermissionModelOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(modelBuilder);

            var options = new PermissionModelOptions();
            configure?.Invoke(options);

            modelBuilder.Entity<PermissionDefinition>(entity =>
            {
                entity.ToTable(options.PermissionsTable, options.Schema);
                entity.HasKey(permission => permission.Code);
                entity.Property(permission => permission.Code).HasMaxLength(CodeLength);
                entity.Property(permission => permission.Description).HasMaxLength(PermissionRules.DescriptionLength);
            });

            modelBuilder.Entity<RoleAssignment>(entity =>
            {
                entity.ToTable(options.RolePermissionsTable, options.Schema);
                entity.HasKey(grant => new { grant.RoleName, grant.PermissionCode, grant.TenantId });
                entity.Property(grant => grant.RoleName).HasMaxLength(SubjectLength);
                entity.Property(grant => grant.PermissionCode).HasMaxLength(CodeLength);
                entity.Property(grant => grant.TenantId).HasMaxLength(TenantLength);
                entity.HasOne<PermissionDefinition>().WithMany().HasForeignKey(grant => grant.PermissionCode).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserAssignment>(entity =>
            {
                entity.ToTable(options.UserPermissionsTable, options.Schema);
                entity.HasKey(assignment => new { assignment.UserId, assignment.PermissionCode, assignment.TenantId });
                entity.Property(assignment => assignment.UserId).HasMaxLength(SubjectLength);
                entity.Property(assignment => assignment.PermissionCode).HasMaxLength(CodeLength);
                entity.Property(assignment => assignment.TenantId).HasMaxLength(TenantLength);
                entity.HasOne<PermissionDefinition>().WithMany().HasForeignKey(assignment => assignment.PermissionCode).OnDelete(DeleteBehavior.Cascade);
            });

            return modelBuilder;
        }
    }
}
