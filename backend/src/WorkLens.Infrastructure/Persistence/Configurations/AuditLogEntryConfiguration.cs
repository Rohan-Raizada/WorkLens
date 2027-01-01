using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("AuditLogEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.EntityName).HasMaxLength(120).IsRequired();
        builder.Property(entry => entry.EntityId).HasMaxLength(128).IsRequired();
        builder.Property(entry => entry.Action).HasMaxLength(32).IsRequired();
        builder.Property(entry => entry.CorrelationId).HasMaxLength(64);
        builder.Property(entry => entry.OccurredUtc).HasPrecision(3);

        builder.HasIndex(entry => new { entry.EntityName, entry.EntityId });
        builder.HasIndex(entry => entry.OccurredUtc);
    }
}
