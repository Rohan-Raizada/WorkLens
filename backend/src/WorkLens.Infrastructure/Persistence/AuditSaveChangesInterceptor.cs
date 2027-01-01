using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WorkLens.Domain.Common;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence.Configurations;

namespace WorkLens.Infrastructure.Persistence;

/// <summary>
/// Populates audit timestamps/actors and writes immutable <see cref="AuditLogEntry"/> rows on every save.
/// Sensitive columns such as password hashes and token hashes are always masked.
/// </summary>
public sealed class AuditSaveChangesInterceptor(
    TimeProvider timeProvider,
    ICurrentUserContext currentUserContext) : SaveChangesInterceptor
{
    private const string RedactedValue = "***";
    private const string ActionCreated = "Create";
    private const string ActionUpdated = "Update";
    private const string ActionDeleted = "Delete";

    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(Employee.PasswordHash),
        nameof(RefreshToken.TokenHash),
        nameof(EmailMessage.Body), // may carry a password reset link
    };

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            ApplyAuditMetadataAndLogEntries(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            ApplyAuditMetadataAndLogEntries(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAuditMetadataAndLogEntries(DbContext context)
    {
        var occurredUtc = timeProvider.GetUtcNow().UtcDateTime;
        var actorUserId = currentUserContext.UserId;
        var auditEntries = new List<AuditLogEntry>();

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is AuditLogEntry || entry.State is EntityState.Unchanged or EntityState.Detached)
            {
                continue;
            }

            if (entry.Entity is IAuditableEntity auditableEntity)
            {
                StampAuditableFields(entry, auditableEntity, actorUserId, occurredUtc);
            }

            auditEntries.Add(BuildAuditLogEntry(entry, actorUserId, occurredUtc));
        }

        if (auditEntries.Count > 0)
        {
            context.Set<AuditLogEntry>().AddRange(auditEntries);
        }
    }

    private static void StampAuditableFields(
        EntityEntry entry,
        IAuditableEntity auditableEntity,
        Guid? actorUserId,
        DateTime occurredUtc)
    {
        if (entry.State == EntityState.Added)
        {
            auditableEntity.CreatedUtc = occurredUtc;
            auditableEntity.CreatedByUserId = actorUserId;
        }

        auditableEntity.UpdatedUtc = occurredUtc;
        auditableEntity.UpdatedByUserId = actorUserId;
        entry.Property(nameof(IAuditableEntity.RowVersion)).CurrentValue = Guid.NewGuid().ToByteArray();
    }

    private AuditLogEntry BuildAuditLogEntry(EntityEntry entry, Guid? actorUserId, DateTime occurredUtc)
    {
        var action = ResolveAction(entry);
        var entityId = ReadEntityId(entry);
        var isCreated = string.Equals(action, ActionCreated, StringComparison.Ordinal);
        var isHardDeleted = string.Equals(action, ActionDeleted, StringComparison.Ordinal) && entry.State == EntityState.Deleted;
        var oldValues = isCreated ? null : SerializePropertyValues(entry, useOriginalValues: true);
        var newValues = isHardDeleted ? null : SerializePropertyValues(entry, useOriginalValues: false);

        return new AuditLogEntry
        {
            EntityName = entry.Metadata.ClrType.Name,
            EntityId = entityId,
            Action = action,
            ActorUserId = actorUserId,
            CorrelationId = currentUserContext.CorrelationId,
            OccurredUtc = occurredUtc,
            OldValuesJson = oldValues,
            NewValuesJson = newValues,
        };
    }

    private static string ResolveAction(EntityEntry entry)
    {
        if (entry.State == EntityState.Added)
        {
            return ActionCreated;
        }

        if (entry.State == EntityState.Deleted)
        {
            return ActionDeleted;
        }

        var isSoftDeleteTransition = entry.Entity is ISoftDeletable { IsDeleted: true }
            && entry.Property(nameof(ISoftDeletable.IsDeleted)).IsModified;

        return isSoftDeleteTransition ? ActionDeleted : ActionUpdated;
    }

    private static string ReadEntityId(EntityEntry entry)
    {
        var primaryKey = entry.Metadata.FindPrimaryKey();
        if (primaryKey is null)
        {
            return string.Empty;
        }

        var keyValues = primaryKey.Properties
            .Select(property => entry.Property(property.Name).CurrentValue?.ToString() ?? string.Empty);

        return string.Join('|', keyValues);
    }

    private static string SerializePropertyValues(EntityEntry entry, bool useOriginalValues)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in entry.Properties)
        {
            var propertyName = property.Metadata.Name;
            if (IsBookkeepingColumn(propertyName))
            {
                continue;
            }

            values[propertyName] = ReadAuditPropertyValue(property, useOriginalValues);
        }

        return JsonSerializer.Serialize(values);
    }

    private static bool IsBookkeepingColumn(string propertyName) =>
        propertyName is nameof(IAuditableEntity.RowVersion) or PersistenceConventions.ActiveMarkerColumn;

    private static object? ReadAuditPropertyValue(PropertyEntry property, bool useOriginalValues)
    {
        if (SensitivePropertyNames.Contains(property.Metadata.Name))
        {
            return RedactedValue;
        }

        return useOriginalValues ? property.OriginalValue : property.CurrentValue;
    }
}
