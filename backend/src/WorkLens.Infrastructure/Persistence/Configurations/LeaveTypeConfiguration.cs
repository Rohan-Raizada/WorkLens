using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class LeaveTypeConfiguration : IEntityTypeConfiguration<LeaveType>
{
    public void Configure(EntityTypeBuilder<LeaveType> builder)
    {
        builder.ToTable("LeaveTypes");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Code).HasMaxLength(40).IsRequired();
        builder.Property(entry => entry.Name).HasMaxLength(60).IsRequired();
        builder.HasUniqueIndexAmongActive(nameof(LeaveType.Code));
        builder.HasUniqueIndexAmongActive(nameof(LeaveType.Name));
        builder.Property(entry => entry.Behavior).HasConversion<string>().HasMaxLength(20);
        builder.Property(entry => entry.CarryForwardDays).HasPrecision(4, 1);
        builder.Property(entry => entry.CreatedUtc).HasPrecision(3);
        builder.Property(entry => entry.UpdatedUtc).HasPrecision(3);
        builder.Property(entry => entry.DeletedUtc).HasPrecision(3);
        builder.Property(entry => entry.RowVersion).IsConcurrencyStamp();
    }
}
