using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Domain.Constants;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>Resolves and caches each employee's active state, permission version, and union of role permissions.</summary>
public sealed class PermissionLookup(
    WorkLensDbContext dbContext,
    IMemoryCache memoryCache,
    IOptions<AuthOptions> options) : IPermissionLookup
{
    private const string CacheKeyPrefix = "employee-access:";

    public async Task<EmployeeAccessSnapshot?> GetAccessSnapshotAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = BuildCacheKey(employeeId);
        if (memoryCache.TryGetValue(cacheKey, out EmployeeAccessSnapshot? cached))
        {
            return cached;
        }

        var snapshot = await LoadFromDatabaseAsync(employeeId, cancellationToken);
        var cacheDuration = TimeSpan.FromSeconds(options.Value.PermissionCacheSeconds);
        memoryCache.Set(cacheKey, snapshot, cacheDuration);
        return snapshot;
    }

    public void InvalidateEmployee(Guid employeeId)
    {
        memoryCache.Remove(BuildCacheKey(employeeId));
    }

    private async Task<EmployeeAccessSnapshot?> LoadFromDatabaseAsync(
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var employee = await dbContext.Employees
            .AsNoTracking()
            .Where(existing => existing.Id == employeeId)
            .Select(existing => new { existing.IsActive, existing.PermissionVersion })
            .FirstOrDefaultAsync(cancellationToken);

        if (employee is null)
        {
            return null;
        }

        var permissionCodes = await dbContext.EmployeeRoles
            .AsNoTracking()
            .Where(assignment => assignment.EmployeeId == employeeId)
            .SelectMany(assignment => assignment.Role.RolePermissions)
            .Select(grant => grant.Permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        return new EmployeeAccessSnapshot
        {
            IsActive = employee.IsActive,
            PermissionVersion = employee.PermissionVersion,
            Permissions = new HashSet<string>(permissionCodes.Concat(PermissionCatalog.AlwaysGranted), StringComparer.Ordinal),
        };
    }

    private static string BuildCacheKey(Guid employeeId) => $"{CacheKeyPrefix}{employeeId:N}";
}
