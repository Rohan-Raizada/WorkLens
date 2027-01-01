using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Changes roles and reporting lines, one write at a time inside a transaction.</summary>
public sealed class EmployeeAssignmentService(
    WorkLensDbContext dbContext,
    AccountAccess access,
    IEmployeeLifecycleService employees,
    TimeProvider timeProvider) : IEmployeeAssignmentService
{
    public async Task<IReadOnlyList<ManagerOption>> ListManagerOptionsAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Employees.AsNoTracking()
            .Where(entry => entry.IsActive && entry.Id != employeeId
                && (entry.EmployeeRoles.Any(held => !held.Role.IsSystemProtected && held.Role.RolePermissions.Any(
                        grant => grant.Permission.Code == PermissionCatalog.LeavesApprove))
                    || dbContext.EmployeeManagerAssignments.Any(
                        line => line.EmployeeId == employeeId && line.ManagerId == entry.Id && line.EffectiveTo == null)))
            .OrderBy(entry => entry.DisplayName)
            .Select(entry => new ManagerOption(
                entry.Id,
                entry.DisplayName,
                entry.EmployeeRoles.Any(held => held.Role.RolePermissions.Any(
                    grant => grant.Permission.Code == PermissionCatalog.LeavesApprove))))
            .ToListAsync(cancellationToken);

    public async Task<EmployeeDetail> SetRolesAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        IReadOnlyList<Guid>? roleIds,
        CancellationToken cancellationToken = default)
    {
        if (callerId == employeeId)
        {
            throw new DomainException(ErrorCodes.EmpCannotChangeOwnRoles);
        }

        var wanted = (roleIds ?? []).Distinct().ToList();
        if (wanted.Count == 0)
        {
            throw new DomainException(ErrorCodes.EmpRolesRequired);
        }

        if (wanted.Count > 1)
        {
            throw new DomainException(ErrorCodes.EmpOneRole);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var employee = await access.LoadForChangeAsync(callerId, employeeId, version, cancellationToken);
        var held = await dbContext.EmployeeRoles
            .Where(link => link.EmployeeId == employeeId)
            .ToListAsync(cancellationToken);
        var added = wanted.Where(id => held.TrueForAll(link => link.RoleId != id)).ToList();
        await access.EnsureRolesAssignableAsync(callerId, added, cancellationToken);
        Remove(callerId, held.Where(link => !wanted.Contains(link.RoleId)));
        dbContext.EmployeeRoles.AddRange(
            added.Select(roleId => new EmployeeRole { EmployeeId = employeeId, RoleId = roleId }));
        employee.PermissionVersion++;
        await dbContext.SaveChangesAsync(cancellationToken);
        await access.EnsureStillManageableAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        access.Forget(employeeId);
        return await employees.GetAsync(employeeId, cancellationToken);
    }

    public async Task<EmployeeDetail> SetManagerAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        Guid? managerId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var employee = await access.LoadForChangeAsync(callerId, employeeId, version, cancellationToken);
        if (managerId is { } chosen)
        {
            await EnsureValidManagerAsync(employeeId, chosen, cancellationToken);
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var current = await dbContext.EmployeeManagerAssignments
            .SingleOrDefaultAsync(row => row.EmployeeId == employeeId && row.EffectiveTo == null, cancellationToken);
        if (current?.ManagerId != managerId)
        {
            Move(current, employeeId, managerId, today);
            employee.PermissionVersion++;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        access.Forget(employeeId);
        return await employees.GetAsync(employeeId, cancellationToken);
    }

    // History is closed, never rewritten.
    private void Move(EmployeeManagerAssignment? current, Guid employeeId, Guid? managerId, DateOnly today)
    {
        if (current is not null)
        {
            current.EffectiveTo = today;
        }

        if (managerId is { } chosen)
        {
            dbContext.EmployeeManagerAssignments.Add(
                new EmployeeManagerAssignment { EmployeeId = employeeId, ManagerId = chosen, EffectiveFrom = today });
        }
    }

    private void Remove(Guid callerId, IEnumerable<EmployeeRole> links)
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var link in links)
        {
            link.MarkDeleted(callerId, nowUtc);
        }
    }

    private async Task EnsureValidManagerAsync(Guid employeeId, Guid managerId, CancellationToken cancellationToken)
    {
        var isActive = await dbContext.Employees.AnyAsync(
            entry => entry.Id == managerId && entry.IsActive, cancellationToken);
        if (!isActive || managerId == employeeId)
        {
            throw new DomainException(ErrorCodes.EmpManagerInvalid);
        }

        var lines = await dbContext.EmployeeManagerAssignments.AsNoTracking()
            .Where(row => row.EffectiveTo == null)
            .ToDictionaryAsync(row => row.EmployeeId, row => row.ManagerId, cancellationToken);
        var visited = new HashSet<Guid>();
        var above = managerId;
        while (visited.Add(above) && lines.TryGetValue(above, out var next))
        {
            if (next == employeeId)
            {
                throw new DomainException(ErrorCodes.EmpManagerCycle);
            }

            above = next;
        }
    }
}
