using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<PermissionEntry>
{
    public void Configure(EntityTypeBuilder<PermissionEntry> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(permission => permission.Id);
        builder.Property(permission => permission.Id).ValueGeneratedNever();
        builder.Property(permission => permission.Code).HasMaxLength(80).IsRequired();
        builder.Property(permission => permission.GroupName).HasMaxLength(60).IsRequired();
        builder.Property(permission => permission.Description).HasMaxLength(250).IsRequired();
        builder.HasIndex(permission => permission.Code).IsUnique();
    }
}
