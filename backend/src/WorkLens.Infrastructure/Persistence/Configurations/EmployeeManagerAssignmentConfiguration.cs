using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeManagerAssignmentConfiguration : IEntityTypeConfiguration<EmployeeManagerAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeManagerAssignment> builder)
    {
        builder.ToTable("EmployeeManagerAssignments");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).ValueGeneratedNever();
        builder.Property(assignment => assignment.CreatedUtc).HasPrecision(3);
        builder.Property(assignment => assignment.UpdatedUtc).HasPrecision(3);
        builder.Property(assignment => assignment.DeletedUtc).HasPrecision(3);
        builder.Property(assignment => assignment.RowVersion).IsConcurrencyStamp();

        builder.HasOne(assignment => assignment.Employee)
            .WithMany()
            .HasForeignKey(assignment => assignment.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(assignment => assignment.Manager)
            .WithMany()
            .HasForeignKey(assignment => assignment.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignment => new { assignment.EmployeeId, assignment.EffectiveFrom });
        builder.HasIndex(assignment => new { assignment.ManagerId, assignment.EffectiveTo });
    }
}
