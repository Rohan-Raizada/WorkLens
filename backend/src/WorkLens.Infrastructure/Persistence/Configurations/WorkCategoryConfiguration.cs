using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class WorkCategoryConfiguration : IEntityTypeConfiguration<WorkCategory>
{
    public void Configure(EntityTypeBuilder<WorkCategory> builder)
    {
        builder.ToTable("WorkCategories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.Code).HasMaxLength(40).IsRequired();
        builder.Property(category => category.Name).HasMaxLength(60).IsRequired();
        builder.Property(category => category.Description).HasMaxLength(250);
        builder.Property(category => category.CreatedUtc).HasPrecision(3);
        builder.Property(category => category.UpdatedUtc).HasPrecision(3);
        builder.Property(category => category.DeletedUtc).HasPrecision(3);
        builder.Property(category => category.RowVersion).IsConcurrencyStamp();
        builder.HasUniqueIndexAmongActive(nameof(WorkCategory.Code));
        builder.HasUniqueIndexAmongActive(nameof(WorkCategory.Name));
    }
}
