using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Settings;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Settings;

/// <summary>Reads settings over their defaults and saves a batch inside one transaction.</summary>
public sealed class SettingsService(WorkLensDbContext dbContext, AccountAccess access) : ISettingsService
{
    public async Task<IReadOnlyDictionary<string, string>> ValuesAsync(CancellationToken cancellationToken = default) =>
        (await ListAsync(cancellationToken))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal);

    public async Task<IReadOnlyList<SettingItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.SystemSettings.AsNoTracking()
            .ToDictionaryAsync(row => row.Key, StringComparer.Ordinal, cancellationToken);
        return [.. SettingCatalog.All.Select(definition => rows.TryGetValue(definition.Key, out var row)
            ? new SettingItem(row.Key, row.Value, VersionOf(row))
            : new SettingItem(definition.Key, definition.Default, string.Empty))];
    }

    public async Task<IReadOnlyList<SettingItem>> SaveAsync(
        IReadOnlyList<SettingChange> changes,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var current = await ListAsync(cancellationToken);
        EnsureNotStale(current, changes);
        var wanted = changes.ToDictionary(change => change.Key, change => change.Value, StringComparer.Ordinal);
        var next = SettingRules.Validate(
            current.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal), wanted);
        await StoreAsync(wanted.Keys, next, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await ListAsync(cancellationToken);
    }

    private static void EnsureNotStale(IReadOnlyList<SettingItem> current, IReadOnlyList<SettingChange> changes)
    {
        foreach (var change in changes)
        {
            var item = current.FirstOrDefault(entry => string.Equals(entry.Key, change.Key, StringComparison.Ordinal));
            if (item is not null && !string.Equals(item.Version, change.Version, StringComparison.Ordinal))
            {
                throw DomainException.ConcurrencyConflict(item.Version);
            }
        }
    }

    private static string VersionOf(SystemSetting row) => Convert.ToBase64String(row.RowVersion);

    private async Task StoreAsync(
        IEnumerable<string> keys,
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.SystemSettings.ToListAsync(cancellationToken);
        foreach (var key in keys)
        {
            var row = rows.Find(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
            if (row is null)
            {
                dbContext.SystemSettings.Add(new SystemSetting { Key = key, Value = values[key] });
            }
            else
            {
                row.Value = values[key];
            }
        }
    }
}
