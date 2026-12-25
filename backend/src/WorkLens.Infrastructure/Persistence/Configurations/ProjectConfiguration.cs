using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(project => project.Id);
        builder.Property(project => project.Id).ValueGeneratedNever();
        builder.Property(project => project.Code).HasMaxLength(10).IsRequired();
        builder.Property(project => project.Name).HasMaxLength(100).IsRequired();
        builder.Property(project => project.Description).HasMaxLength(2000);
        builder.Property(project => project.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(project => project.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(project => project.StatusBeforeArchive).HasConversion<string>().HasMaxLength(20);
        builder.Property(project => project.EstimatedHours).HasPrecision(8, 1);
        builder.Property(project => project.CreatedUtc).HasPrecision(3);
        builder.Property(project => project.UpdatedUtc).HasPrecision(3);
        builder.Property(project => project.DeletedUtc).HasPrecision(3);
        builder.Property(project => project.RowVersion).IsConcurrencyStamp();
        builder.HasOne<Employee>().WithMany()
            .HasForeignKey(project => project.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasUniqueIndexAmongActive(nameof(Project.Code));
        builder.HasIndex(project => project.Name);
    }
}
