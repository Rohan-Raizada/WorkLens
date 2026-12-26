using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");
        builder.HasKey(team => team.Id);
        builder.Property(team => team.Id).ValueGeneratedNever();
        builder.Property(team => team.Name).HasMaxLength(80).IsRequired();
        builder.Property(team => team.Description).HasMaxLength(300);
        builder.HasUniqueIndexAmongActive(nameof(Team.Name));
        builder.Property(team => team.CreatedUtc).HasPrecision(3);
        builder.Property(team => team.UpdatedUtc).HasPrecision(3);
        builder.Property(team => team.DeletedUtc).HasPrecision(3);
        builder.Property(team => team.RowVersion).IsConcurrencyStamp();
        builder.HasOne<Employee>().WithMany()
            .HasForeignKey(team => team.LeadId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
