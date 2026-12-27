using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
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

    public async Task EnsureRolesAssignableAsync(
        Guid callerId,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken)
    {
        var roles = await dbContext.Roles.AsNoTracking()
            .Where(role => roleIds.Contains(role.Id))
            .Select(role => role.RolePermissions.Select(grant => grant.Permission.Code).ToList())
            .ToListAsync(cancellationToken);
        if (roles.Count != roleIds.Count)
        {
            throw new DomainException(ErrorCodes.EmpRoleInvalid);
        }

        await EnsureNotAboveCallerAsync(callerId, roles.SelectMany(codes => codes), cancellationToken);
        await EnsureRolesFreeAsync(roleIds, cancellationToken);
    }

    /// <summary>A role only one person can hold is refused while an active person holds it.</summary>
    public async Task EnsureRolesFreeAsync(IReadOnlyList<Guid> roleIds, CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.Roles.AnyAsync(
            role => roleIds.Contains(role.Id) && role.IsSingleHolder
                && dbContext.EmployeeRoles.Any(held => held.RoleId == role.Id && held.Employee.IsActive),
            cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.EmpRoleTaken);
        }
    }

    /// <summary>Takes the write lock and returns the account, if the caller may change it.</summary>
    public async Task<Employee> LoadForChangeAsync(
        Guid callerId,
        Guid employeeId,
        string? version,
        CancellationToken cancellationToken)
    {
        await LockWritesAsync(cancellationToken);
        var employee = await dbContext.Employees
            .SingleOrDefaultAsync(entry => entry.Id == employeeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        await EnsureAccountNotAboveCallerAsync(callerId, employeeId, cancellationToken);
        var current = Convert.ToBase64String(employee.RowVersion);
        if (version is not null && !string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }

        return employee;
    }

    /// <summary>Somebody active must still be able to manage accounts and roles.</summary>
    public async Task EnsureStillManageableAsync(CancellationToken cancellationToken)
    {
        await EnsureSomeoneHoldsAsync(PermissionCatalog.EmployeesManage, ErrorCodes.EmpLastAdmin, cancellationToken);
        await EnsureSomeoneHoldsAsync(PermissionCatalog.RolesManage, ErrorCodes.RoleLastRoleManager, cancellationToken);
    }

    private async Task EnsureSomeoneHoldsAsync(string permission, string errorCode, CancellationToken cancellationToken)
    {
        var isHeld = await dbContext.Employees.AnyAsync(
            employee => employee.IsActive && employee.EmployeeRoles.Any(
                link => link.Role.RolePermissions.Any(grant => grant.Permission.Code == permission)),
            cancellationToken);
        if (!isHeld)
        {
            throw new DomainException(errorCode);
        }
    }

    /// <summary>A chosen office must be open. A new account needs one as soon as any office exists.</summary>
    public async Task EnsureOfficeValidAsync(Guid? officeId, bool isRequired, CancellationToken cancellationToken)
    {
        var isValid = officeId is { } chosen
            ? await dbContext.Offices.AnyAsync(office => office.Id == chosen && office.IsActive, cancellationToken)
            : !isRequired || !await dbContext.Offices.AnyAsync(office => office.IsActive, cancellationToken);
        if (!isValid)
        {
            throw new DomainException(ErrorCodes.EmpOfficeInvalid);
        }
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
