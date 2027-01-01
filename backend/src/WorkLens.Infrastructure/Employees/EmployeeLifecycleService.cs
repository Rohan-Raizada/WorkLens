using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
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
            .Select(link => new { link.RoleId, link.Role.Name })
            .ToListAsync(cancellationToken);
        var managerId = await dbContext.EmployeeManagerAssignments.AsNoTracking()
            .Where(row => row.EmployeeId == employeeId && row.EffectiveTo == null)
            .Select(row => (Guid?)row.ManagerId)
            .SingleOrDefaultAsync(cancellationToken);
        return new EmployeeDetail
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            DisplayName = employee.DisplayName,
            Email = employee.Email,
            JoiningDate = employee.JoinDate,
            OfficeId = employee.OfficeId,
            IsActive = employee.IsActive,
            Roles = [.. roles.Select(role => role.Name).Order(StringComparer.Ordinal)],
            RoleIds = [.. roles.Select(role => role.RoleId)],
            ManagerId = managerId,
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
        var employee = await access.LoadForChangeAsync(callerId, employeeId, version, cancellationToken);

        if (!string.Equals(employee.Email, valid.Email, StringComparison.Ordinal))
        {
            await access.EnsureEmailFreeAsync(valid.Email!, employeeId, cancellationToken);
            await access.EndSessionsAsync(employeeId, cancellationToken);
        }

        if (valid.OfficeId is { } officeId && officeId != employee.OfficeId)
        {
            await access.EnsureOfficeValidAsync(officeId, isRequired: false, cancellationToken);
            employee.OfficeId = officeId;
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
        var employee = await access.LoadForChangeAsync(callerId, employeeId, version, cancellationToken);
        var hasReports = await dbContext.EmployeeManagerAssignments.AnyAsync(
            row => row.ManagerId == employeeId && row.EffectiveTo == null && row.Employee.IsActive,
            cancellationToken);
        if (hasReports)
        {
            throw new DomainException(ErrorCodes.EmpHasActiveReports);
        }

        var ledTeams = await dbContext.Teams.Where(team => team.LeadId == employeeId)
            .ToListAsync(cancellationToken);
        ledTeams.ForEach(team => team.LeadId = null);
        dbContext.TeamMemberships.RemoveRange(await dbContext.TeamMemberships
            .Where(membership => membership.EmployeeId == employeeId)
            .ToListAsync(cancellationToken));
        employee.IsActive = false;
        employee.LastWorkingDate = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        employee.PermissionVersion++;
        await access.EndSessionsAsync(employeeId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await access.EnsureStillManageableAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        access.Forget(employeeId);
    }

    public async Task<TemporaryCredential> ReactivateAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var employee = await access.LoadForChangeAsync(callerId, employeeId, version: null, cancellationToken);
        if (employee.IsActive)
        {
            throw new DomainException(ErrorCodes.EmpNotInactive);
        }

        var roleIds = await dbContext.EmployeeRoles.Where(link => link.EmployeeId == employeeId)
            .Select(link => link.RoleId)
            .ToListAsync(cancellationToken);
        await access.EnsureRolesFreeAsync(roleIds, cancellationToken);

        var password = TemporaryPassword.Generate();
        employee.IsActive = true;
        employee.LastWorkingDate = null;
        await PasswordHistory.RememberAsync(dbContext, employee, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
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

    private async Task<Employee> LoadAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await dbContext.Employees.SingleOrDefaultAsync(entry => entry.Id == employeeId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);
}
