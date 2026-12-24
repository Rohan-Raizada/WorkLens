using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).ValueGeneratedNever();
        builder.Property(token => token.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(token => token.CreatedUtc).HasPrecision(3);
        builder.Property(token => token.ExpiresUtc).HasPrecision(3);
        // A concurrency token, so only one of several simultaneous rotations can revoke a token.
        builder.Property(token => token.RevokedUtc).HasPrecision(3).IsConcurrencyToken();

        builder.HasOne(token => token.Employee)
            .WithMany()
            .HasForeignKey(token => token.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => token.FamilyId);
        builder.HasQueryFilter(token => !token.Employee.IsDeleted);
    }
}
