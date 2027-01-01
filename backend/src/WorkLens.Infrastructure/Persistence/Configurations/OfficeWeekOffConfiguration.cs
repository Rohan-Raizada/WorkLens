using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class OfficeWeekOffConfiguration : IEntityTypeConfiguration<OfficeWeekOff>
{
    public void Configure(EntityTypeBuilder<OfficeWeekOff> builder)
    {
        builder.ToTable("OfficeWeekOffs");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Day).HasConversion<string>().HasMaxLength(10);
        builder.HasIndex(entry => new { entry.OfficeId, entry.EffectiveFrom });
        builder.Property(entry => entry.CreatedUtc).HasPrecision(3);
        builder.Property(entry => entry.UpdatedUtc).HasPrecision(3);
        builder.Property(entry => entry.DeletedUtc).HasPrecision(3);
        builder.Property(entry => entry.RowVersion).IsConcurrencyStamp();
        builder.HasOne<Office>().WithMany()
            .HasForeignKey(entry => entry.OfficeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
