using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.HasKey(employee => employee.Id);
        builder.Property(employee => employee.Id).ValueGeneratedNever();
        builder.Property(employee => employee.EmployeeCode).HasMaxLength(40).IsRequired();
        builder.Property(employee => employee.Email).HasMaxLength(256).IsRequired();
        builder.Property(employee => employee.DisplayName).HasMaxLength(120).IsRequired();
        builder.Property(employee => employee.PreferredName).HasMaxLength(50);
        builder.Property(employee => employee.Phone).HasMaxLength(16);
        builder.Property(employee => employee.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(employee => employee.CreatedUtc).HasPrecision(3);
        builder.Property(employee => employee.UpdatedUtc).HasPrecision(3);
        builder.Property(employee => employee.DeletedUtc).HasPrecision(3);
        builder.Property(employee => employee.LockedOutUntilUtc).HasPrecision(3);
        builder.Property(employee => employee.RowVersion).IsConcurrencyStamp();

        builder.HasOne(employee => employee.Office)
            .WithMany()
            .HasForeignKey(employee => employee.OfficeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Team>()
            .WithMany()
            .HasForeignKey(employee => employee.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasUniqueIndexAmongActive(nameof(Employee.Email));
        builder.HasUniqueIndexAmongActive(nameof(Employee.EmployeeCode));
    }
}
