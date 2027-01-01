using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class ProjectStatusHistoryConfiguration : IEntityTypeConfiguration<ProjectStatusHistory>
{
    public void Configure(EntityTypeBuilder<ProjectStatusHistory> builder)
    {
        builder.ToTable("ProjectStatusHistory");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.FromStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(entry => entry.ToStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(entry => entry.Reason).HasMaxLength(500);
        builder.Property(entry => entry.ChangedUtc).HasPrecision(3);
        builder.Property(entry => entry.CreatedUtc).HasPrecision(3);
        builder.Property(entry => entry.UpdatedUtc).HasPrecision(3);
        builder.Property(entry => entry.DeletedUtc).HasPrecision(3);
        builder.Property(entry => entry.RowVersion).IsConcurrencyStamp();
        builder.HasOne<Project>().WithMany()
            .HasForeignKey(entry => entry.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany()
            .HasForeignKey(entry => entry.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.ProjectId, entry.ChangedUtc });
    }
}
