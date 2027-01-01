using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class ActivityTypeConfiguration : IEntityTypeConfiguration<ActivityType>
{
    public void Configure(EntityTypeBuilder<ActivityType> builder)
    {
        builder.ToTable("ActivityTypes");
        builder.HasKey(type => type.Id);
        builder.Property(type => type.Id).ValueGeneratedNever();
        builder.Property(type => type.Code).HasMaxLength(40).IsRequired();
        builder.Property(type => type.Name).HasMaxLength(60).IsRequired();
        builder.Property(type => type.Bucket).HasConversion<string>().HasMaxLength(20);
        builder.Property(type => type.CreatedUtc).HasPrecision(3);
        builder.Property(type => type.UpdatedUtc).HasPrecision(3);
        builder.Property(type => type.DeletedUtc).HasPrecision(3);
        builder.Property(type => type.RowVersion).IsConcurrencyStamp();
        builder.HasOne<WorkCategory>()
            .WithMany()
            .HasForeignKey(type => type.DefaultWorkCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasUniqueIndexAmongActive(nameof(ActivityType.Code));
        builder.HasUniqueIndexAmongActive(nameof(ActivityType.Name));
    }
}
