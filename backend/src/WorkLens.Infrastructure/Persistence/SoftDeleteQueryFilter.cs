using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Common;

namespace WorkLens.Infrastructure.Persistence;

/// <summary>Applies the global query filter excluding softly deleted rows to every <see cref="ISoftDeletable"/> entity.</summary>
public static class SoftDeleteQueryFilter
{
    public static void ApplyToAll(ModelBuilder modelBuilder)
    {
        var softDeletableTypes = modelBuilder.Model.GetEntityTypes()
            .Select(entityType => entityType.ClrType)
            .Where(clrType => typeof(ISoftDeletable).IsAssignableFrom(clrType));

        foreach (var clrType in softDeletableTypes)
        {
            var parameter = Expression.Parameter(clrType, "entity");
            var isDeletedProperty = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
            var isNotDeleted = Expression.Not(isDeletedProperty);
            var lambda = Expression.Lambda(isNotDeleted, parameter);

            modelBuilder.Entity(clrType).HasQueryFilter(lambda);
        }
    }
}
