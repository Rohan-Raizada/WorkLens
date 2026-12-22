using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeRoleConfiguration : IEntityTypeConfiguration<EmployeeRole>
{
    public void Configure(EntityTypeBuilder<EmployeeRole> builder)
    {
        builder.ToTable("EmployeeRoles");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).ValueGeneratedNever();
        builder.Property(assignment => assignment.Scope).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(assignment => assignment.CreatedUtc).HasPrecision(3);
        builder.Property(assignment => assignment.UpdatedUtc).HasPrecision(3);
        builder.Property(assignment => assignment.DeletedUtc).HasPrecision(3);
        builder.Property(assignment => assignment.RowVersion).IsRowVersion();

        builder.HasOne(assignment => assignment.Employee)
            .WithMany(employee => employee.EmployeeRoles)
            .HasForeignKey(assignment => assignment.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(assignment => assignment.Role)
            .WithMany()
            .HasForeignKey(assignment => assignment.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignment => new { assignment.EmployeeId, assignment.RoleId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
