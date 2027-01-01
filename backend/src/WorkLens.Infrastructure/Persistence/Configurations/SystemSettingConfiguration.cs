using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("SystemSettings");
        builder.HasKey(setting => setting.Id);
        builder.Property(setting => setting.Id).ValueGeneratedNever();
        builder.Property(setting => setting.Key).HasMaxLength(80).IsRequired();
        builder.Property(setting => setting.Value).HasMaxLength(100).IsRequired();
        builder.Property(setting => setting.CreatedUtc).HasPrecision(3);
        builder.Property(setting => setting.UpdatedUtc).HasPrecision(3);
        builder.Property(setting => setting.DeletedUtc).HasPrecision(3);
        builder.Property(setting => setting.RowVersion).IsConcurrencyStamp();
        builder.HasUniqueIndexAmongActive(nameof(SystemSetting.Key));
    }
}
