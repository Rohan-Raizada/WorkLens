using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WorkLens.Infrastructure.Persistence.Configurations;

/// <summary>Mappings for behaviour MySQL has no built-in support for: row versions and filtered unique indexes.</summary>
internal static class PersistenceConventions
{
    /// <summary>Generated column that is 1 for a live row and NULL for a soft-deleted one.</summary>
    public const string ActiveMarkerColumn = "ActiveMarker";

    private const int ConcurrencyStampLength = 16;
    private const string ActiveMarkerSql = "CASE WHEN `IsDeleted` = 0 THEN 1 END";

    /// <summary>A version value the application replaces on every write (see AuditSaveChangesInterceptor).</summary>
    public static PropertyBuilder<byte[]> IsConcurrencyStamp(this PropertyBuilder<byte[]> property) =>
        property.HasMaxLength(ConcurrencyStampLength).IsFixedLength().IsConcurrencyToken();

    /// <summary>
    /// Unique only among rows that are not soft-deleted. MySQL never treats NULLs as equal,
    /// so deleted rows (marker NULL) cannot collide with anything.
    /// </summary>
    public static void HasUniqueIndexAmongActive<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        params string[] propertyNames)
        where TEntity : class
    {
        builder.Property<int?>(ActiveMarkerColumn).HasComputedColumnSql(ActiveMarkerSql, stored: true);
        string[] indexedColumns = [.. propertyNames, ActiveMarkerColumn];
        builder.HasIndex(indexedColumns).IsUnique();
    }
}
