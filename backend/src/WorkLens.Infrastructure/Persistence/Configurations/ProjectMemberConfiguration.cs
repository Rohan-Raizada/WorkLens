using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("ProjectMembers");
        builder.HasKey(member => member.Id);
        builder.Property(member => member.Id).ValueGeneratedNever();
        builder.Property(member => member.CreatedUtc).HasPrecision(3);
        builder.Property(member => member.UpdatedUtc).HasPrecision(3);
        builder.Property(member => member.DeletedUtc).HasPrecision(3);
        builder.Property(member => member.RowVersion).IsConcurrencyStamp();
        builder.HasOne<Project>().WithMany()
            .HasForeignKey(member => member.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany()
            .HasForeignKey(member => member.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(member => new { member.ProjectId, member.LeftOn });
    }
}
