using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class OfficeConfiguration : IEntityTypeConfiguration<Office>
{
    public void Configure(EntityTypeBuilder<Office> builder)
    {
        builder.ToTable("Offices");
        builder.HasKey(office => office.Id);
        builder.Property(office => office.Id).ValueGeneratedNever();
        builder.Property(office => office.Code).HasMaxLength(40).IsRequired();
        builder.Property(office => office.Name).HasMaxLength(100).IsRequired();
        builder.Property(office => office.TimeZoneId).HasMaxLength(64).IsRequired();
        builder.Property(office => office.CreatedUtc).HasPrecision(3);
        builder.Property(office => office.UpdatedUtc).HasPrecision(3);
        builder.Property(office => office.DeletedUtc).HasPrecision(3);
        builder.Property(office => office.RowVersion).IsRowVersion();
        builder.HasIndex(office => office.Code).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}
