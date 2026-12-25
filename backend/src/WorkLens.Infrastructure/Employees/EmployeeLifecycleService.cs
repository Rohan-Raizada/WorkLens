using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Edits, deactivates and reactivates accounts, one write at a time inside a transaction.</summary>
public sealed class EmployeeLifecycleService(
    WorkLensDbContext dbContext,
    AccountAccess access,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider) : IEmployeeLifecycleService
{
    public async Task<EmployeeDetail> GetAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await LoadAsync(employeeId, cancellationToken);
        var roles = await dbContext.EmployeeRoles.AsNoTracking()
            .Where(link => link.EmployeeId == employeeId)
            .Select(link => link.Role.Name)
            .ToListAsync(cancellationToken);
        return new EmployeeDetail
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            DisplayName = employee.DisplayName,
            Email = employee.Email,
            JoiningDate = employee.JoinDate,
            IsActive = employee.IsActive,
            Roles = [.. roles.Order(StringComparer.Ordinal)],
            Version = Convert.ToBase64String(employee.RowVersion),
        };
    }

    public async Task<EmployeeDetail> UpdateAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        EmployeeChanges changes,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var valid = EmployeeRules.Validate(changes, today);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var employee = await LoadForChangeAsync(callerId, employeeId, cancellationToken);
        EnsureCurrent(employee, version);

        if (!string.Equals(employee.Email, valid.Email, StringComparison.Ordinal))
        {
            await access.EnsureEmailFreeAsync(valid.Email!, employeeId, cancellationToken);
            await access.EndSessionsAsync(employeeId, cancellationToken);
        }

        employee.DisplayName = valid.DisplayName!;
        employee.Email = valid.Email!;
        employee.JoinDate = valid.JoiningDate!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(employeeId, cancellationToken);
    }

    public async Task DeactivateAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        CancellationToken cancellationToken = default)
    {
        if (callerId == employeeId)
        {
            throw new DomainException(ErrorCodes.EmpCannotDeactivateSelf);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var employee = await LoadForChangeAsync(callerId, employeeId, cancellationToken);
        EnsureCurrent(employee, version);
        employee.IsActive = false;
        employee.LastWorkingDate = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        employee.PermissionVersion++;
        await access.EndSessionsAsync(employeeId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await EnsureSomeoneHoldsAsync(PermissionCatalog.EmployeesManage, ErrorCodes.EmpLastAdmin, cancellationToken);
        await EnsureSomeoneHoldsAsync(PermissionCatalog.RolesManage, ErrorCodes.RoleLastRoleManager, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        access.Forget(employeeId);
    }

    public async Task<TemporaryCredential> ReactivateAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var employee = await LoadForChangeAsync(callerId, employeeId, cancellationToken);
        if (employee.IsActive)
        {
            throw new DomainException(ErrorCodes.EmpNotInactive);
        }

        var password = TemporaryPassword.Generate();
        employee.IsActive = true;
        employee.LastWorkingDate = null;
        employee.PasswordHash = passwordHasher.HashPassword(password);
        employee.MustChangePassword = true;
        employee.FailedLoginCount = 0;
        employee.LockedOutUntilUtc = null;
        employee.PermissionVersion++;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        access.Forget(employeeId);
        return new TemporaryCredential(employee.Id, employee.EmployeeCode, employee.Email, password);
    }

    private static void EnsureCurrent(Employee employee, string version)
    {
        var current = Convert.ToBase64String(employee.RowVersion);
        if (!string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }
    }

    private async Task<Employee> LoadAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await dbContext.Employees.SingleOrDefaultAsync(entry => entry.Id == employeeId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);

    private async Task<Employee> LoadForChangeAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var employee = await LoadAsync(employeeId, cancellationToken);
        await access.EnsureAccountNotAboveCallerAsync(callerId, employeeId, cancellationToken);
        return employee;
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
}
