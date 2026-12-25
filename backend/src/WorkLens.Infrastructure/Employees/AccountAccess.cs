using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Domain.Constants;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Checks and steps shared by everything that writes to an account.</summary>
public sealed class AccountAccess(
    WorkLensDbContext dbContext,
    IPermissionLookup permissionLookup,
    TimeProvider timeProvider)
{
    // The same row the role editor holds, so a role cannot be deleted while it is being handed out.
    public Task<int> LockWritesAsync(CancellationToken cancellationToken) =>
        dbContext.Permissions
            .Where(permission => permission.Code == PermissionCatalog.RolesManage)
            .ExecuteUpdateAsync(
                update => update.SetProperty(permission => permission.GroupName, permission => permission.GroupName),
                cancellationToken);

    public async Task EnsureEmailFreeAsync(string email, Guid? ownId, CancellationToken cancellationToken)
    {
        // Inactive and deleted accounts keep their address.
        var isTaken = await dbContext.Employees.IgnoreQueryFilters()
            .AnyAsync(entry => entry.Email == email && entry.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.EmpEmailDuplicate);
        }
    }

    /// <summary>Refuses access the caller does not hold, apart from everyday work permissions.</summary>
    public async Task EnsureNotAboveCallerAsync(
        Guid callerId,
        IEnumerable<string> permissions,
        CancellationToken cancellationToken)
    {
        var caller = await permissionLookup.GetAccessSnapshotAsync(callerId, cancellationToken);
        bool IsBeyondCaller(string code) =>
            !WorkPermissions.All.Contains(code) && caller?.Permissions.Contains(code) != true;
        if (permissions.Any(IsBeyondCaller))
        {
            throw new DomainException(ErrorCodes.RoleScopeExceedsCaller);
        }
    }

    public async Task EnsureAccountNotAboveCallerAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var held = await dbContext.EmployeeRoles.AsNoTracking()
            .Where(link => link.EmployeeId == employeeId)
            .SelectMany(link => link.Role.RolePermissions)
            .Select(grant => grant.Permission.Code)
            .ToListAsync(cancellationToken);
        await EnsureNotAboveCallerAsync(callerId, held, cancellationToken);
    }

    public Task<int> EndSessionsAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        DateTime? revokedUtc = timeProvider.GetUtcNow().UtcDateTime;
        return dbContext.RefreshTokens
            .Where(token => token.EmployeeId == employeeId && token.RevokedUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedUtc, revokedUtc), cancellationToken);
    }

    public void Forget(Guid employeeId) => permissionLookup.InvalidateEmployee(employeeId);
}
