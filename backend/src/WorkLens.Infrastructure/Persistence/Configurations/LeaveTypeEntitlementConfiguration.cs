using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class LeaveTypeEntitlementConfiguration : IEntityTypeConfiguration<LeaveTypeEntitlement>
{
    public void Configure(EntityTypeBuilder<LeaveTypeEntitlement> builder)
    {
        builder.ToTable("LeaveTypeEntitlements");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Days).HasPrecision(4, 1);
        builder.HasOne<LeaveType>().WithMany()
            .HasForeignKey(entry => entry.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.LeaveTypeId, entry.FromYear });
        builder.Property(entry => entry.CreatedUtc).HasPrecision(3);
        builder.Property(entry => entry.UpdatedUtc).HasPrecision(3);
        builder.Property(entry => entry.DeletedUtc).HasPrecision(3);
        builder.Property(entry => entry.RowVersion).IsConcurrencyStamp();
    }
}
