using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Id).ValueGeneratedNever();
        builder.Property(role => role.Name).HasMaxLength(80).IsRequired();
        builder.Property(role => role.Description).HasMaxLength(250).IsRequired();
        builder.Property(role => role.CreatedUtc).HasPrecision(3);
        builder.Property(role => role.UpdatedUtc).HasPrecision(3);
        builder.Property(role => role.DeletedUtc).HasPrecision(3);
        builder.Property(role => role.RowVersion).IsConcurrencyStamp();
        builder.Property(role => role.Code).HasMaxLength(80).IsRequired();
        builder.HasUniqueIndexAmongActive(nameof(Role.Name));
        builder.HasUniqueIndexAmongActive(nameof(Role.Code));
    }
}
