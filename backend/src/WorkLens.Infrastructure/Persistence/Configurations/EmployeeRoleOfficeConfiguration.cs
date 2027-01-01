using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeRoleOfficeConfiguration : IEntityTypeConfiguration<EmployeeRoleOffice>
{
    public void Configure(EntityTypeBuilder<EmployeeRoleOffice> builder)
    {
        builder.ToTable("EmployeeRoleOffices");
        builder.HasKey(link => new { link.EmployeeRoleId, link.OfficeId });

        builder.HasOne(link => link.EmployeeRole)
            .WithMany(assignment => assignment.Offices)
            .HasForeignKey(link => link.EmployeeRoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(link => link.Office)
            .WithMany()
            .HasForeignKey(link => link.OfficeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(link => !link.EmployeeRole.IsDeleted);
    }
}
