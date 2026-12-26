using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class BlockerTypeConfiguration : IEntityTypeConfiguration<BlockerType>
{
    public void Configure(EntityTypeBuilder<BlockerType> builder)
    {
        builder.ToTable("BlockerTypes");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Code).HasMaxLength(40).IsRequired();
        builder.Property(entry => entry.Name).HasMaxLength(60).IsRequired();
        builder.HasUniqueIndexAmongActive(nameof(BlockerType.Code));
        builder.HasUniqueIndexAmongActive(nameof(BlockerType.Name));
        builder.Property(entry => entry.CreatedUtc).HasPrecision(3);
        builder.Property(entry => entry.UpdatedUtc).HasPrecision(3);
        builder.Property(entry => entry.DeletedUtc).HasPrecision(3);
        builder.Property(entry => entry.RowVersion).IsConcurrencyStamp();
    }
}
