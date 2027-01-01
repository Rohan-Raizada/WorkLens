using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermissionGrant>
{
    public void Configure(EntityTypeBuilder<RolePermissionGrant> builder)
    {
        builder.ToTable("RolePermissions");
        builder.HasKey(grant => new { grant.RoleId, grant.PermissionId });

        builder.HasOne(grant => grant.Role)
            .WithMany(role => role.RolePermissions)
            .HasForeignKey(grant => grant.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(grant => grant.Permission)
            .WithMany()
            .HasForeignKey(grant => grant.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(grant => !grant.Role.IsDeleted);
    }
}
