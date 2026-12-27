using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Reads and changes the caller's own record.</summary>
public sealed class ProfileService(WorkLensDbContext dbContext) : IProfileService
{
    public async Task<Profile> GetAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await LoadAsync(employeeId, cancellationToken);
        var teams = await dbContext.Teams
            .Where(entry => dbContext.TeamMemberships.Any(membership => membership.TeamId == entry.Id && membership.EmployeeId == employeeId))
            .Select(entry => entry.Name)
            .ToListAsync(cancellationToken);
        var office = await dbContext.Offices.Where(entry => entry.Id == employee.OfficeId)
            .Select(entry => entry.Name)
            .FirstOrDefaultAsync(cancellationToken);
        var manager = await dbContext.EmployeeManagerAssignments
            .Where(row => row.EmployeeId == employeeId && row.EffectiveTo == null)
            .Join(dbContext.Employees, row => row.ManagerId, person => person.Id, (_, person) => person.DisplayName)
            .FirstOrDefaultAsync(cancellationToken);
        var roles = await dbContext.EmployeeRoles.Where(link => link.EmployeeId == employeeId)
            .Select(link => link.Role.Name)
            .ToListAsync(cancellationToken);
        return new Profile(
            employee.EmployeeCode,
            employee.DisplayName,
            employee.PreferredName,
            employee.Email,
            employee.Phone,
            teams.Count == 0 ? null : string.Join(", ", teams.Order(StringComparer.Ordinal)),
            manager,
            office,
            [.. roles.Order(StringComparer.Ordinal)],
            employee.JoinDate,
            Convert.ToBase64String(employee.RowVersion));
    }

    public async Task<Profile> UpdateAsync(
        Guid employeeId,
        string version,
        ProfileChanges changes,
        CancellationToken cancellationToken = default)
    {
        var valid = ProfileRules.Validate(changes);
        var employee = await LoadAsync(employeeId, cancellationToken);
        var current = Convert.ToBase64String(employee.RowVersion);
        if (!string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }

        employee.PreferredName = valid.PreferredName;
        employee.Phone = valid.Phone;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(employeeId, cancellationToken);
    }

    private async Task<Employee> LoadAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await dbContext.Employees.SingleOrDefaultAsync(entry => entry.Id == employeeId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);
}
