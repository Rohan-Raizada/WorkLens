using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Creates accounts and resets their passwords. A caller can only act on access they hold, apart from work permissions.</summary>
public sealed class EmployeeService(
    WorkLensDbContext dbContext,
    IPermissionLookup permissionLookup,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider) : IEmployeeService
{
    private const string CodePrefix = "EMP";
    private const string CodeNumberFormat = "D5";

    public async Task<PagedResult<EmployeeSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var validation = page.Validate();
        if (validation.IsFailure)
        {
            throw new DomainException(validation.Error.Code);
        }

        var items = await Summaries()
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);
        var total = await dbContext.Employees.CountAsync(cancellationToken);
        return new PagedResult<EmployeeSummary> { Items = items, Page = page.Page, PageSize = page.PageSize, TotalCount = total };
    }

    public async Task<TemporaryCredential> CreateAsync(
        Guid callerId,
        NewEmployeeInput input,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var valid = EmployeeRules.Validate(input, today);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockAccountWritesAsync(cancellationToken);
        await EnsureEmailFreeAsync(valid.Email!, cancellationToken);
        await EnsureRolesAssignableAsync(callerId, valid.RoleIds!, cancellationToken);

        var password = TemporaryPassword.Generate();
        var employee = await AddEmployeeAsync(valid, password, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new TemporaryCredential(employee.Id, employee.EmployeeCode, employee.Email, password);
    }

    public async Task<TemporaryCredential> ResetPasswordAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        if (callerId == employeeId)
        {
            throw new DomainException(ErrorCodes.EmpCannotResetSelf);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockAccountWritesAsync(cancellationToken);
        var employee = await dbContext.Employees.SingleOrDefaultAsync(entry => entry.Id == employeeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        await EnsureNotAboveCallerAsync(callerId, await PermissionsOfAsync(employeeId, cancellationToken), cancellationToken);

        var password = TemporaryPassword.Generate();
        await ReplacePasswordAsync(employee, password, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        permissionLookup.InvalidateEmployee(employeeId);
        return new TemporaryCredential(employee.Id, employee.EmployeeCode, employee.Email, password);
    }

    private IQueryable<EmployeeSummary> Summaries() =>
        dbContext.Employees.AsNoTracking()
            .OrderBy(employee => employee.DisplayName)
            .ThenBy(employee => employee.EmployeeCode)
            .Select(employee => new EmployeeSummary
            {
                Id = employee.Id,
                EmployeeCode = employee.EmployeeCode,
                DisplayName = employee.DisplayName,
                Email = employee.Email,
                IsActive = employee.IsActive,
                Roles = employee.EmployeeRoles.Select(held => held.Role.Name).OrderBy(name => name).ToList(),
            });

    private async Task<Employee> AddEmployeeAsync(
        NewEmployeeInput input,
        string password,
        CancellationToken cancellationToken)
    {
        var employee = new Employee
        {
            EmployeeCode = await NextCodeAsync(cancellationToken),
            Email = input.Email!,
            DisplayName = $"{input.FirstName} {input.LastName}",
            PasswordHash = passwordHasher.HashPassword(password),
            JoinDate = input.JoiningDate!.Value,
        };
        dbContext.Employees.Add(employee);
        dbContext.EmployeeRoles.AddRange(input.RoleIds!.Select(
            roleId => new EmployeeRole { EmployeeId = employee.Id, RoleId = roleId }));
        return employee;
    }

    private async Task ReplacePasswordAsync(Employee employee, string password, CancellationToken cancellationToken)
    {
        employee.PasswordHash = passwordHasher.HashPassword(password);
        employee.MustChangePassword = true;
        employee.FailedLoginCount = 0;
        employee.LockedOutUntilUtc = null;
        employee.PermissionVersion++;

        DateTime? revokedUtc = timeProvider.GetUtcNow().UtcDateTime;
        await dbContext.RefreshTokens
            .Where(token => token.EmployeeId == employee.Id && token.RevokedUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedUtc, revokedUtc), cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // The same row the role editor holds, so a role cannot be deleted while it is being handed out.
    private Task<int> LockAccountWritesAsync(CancellationToken cancellationToken) =>
        dbContext.Permissions
            .Where(permission => permission.Code == PermissionCatalog.RolesManage)
            .ExecuteUpdateAsync(
                update => update.SetProperty(permission => permission.GroupName, permission => permission.GroupName),
                cancellationToken);

    private async Task EnsureEmailFreeAsync(string email, CancellationToken cancellationToken)
    {
        // Inactive and deleted accounts keep their address.
        if (await dbContext.Employees.IgnoreQueryFilters().AnyAsync(entry => entry.Email == email, cancellationToken))
        {
            throw new DomainException(ErrorCodes.EmpEmailDuplicate);
        }
    }

    private async Task EnsureRolesAssignableAsync(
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
    }

    private async Task<List<string>> PermissionsOfAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await dbContext.EmployeeRoles.AsNoTracking()
            .Where(held => held.EmployeeId == employeeId)
            .SelectMany(held => held.Role.RolePermissions)
            .Select(grant => grant.Permission.Code)
            .ToListAsync(cancellationToken);

    private async Task EnsureNotAboveCallerAsync(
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

    private async Task<string> NextCodeAsync(CancellationToken cancellationToken)
    {
        // Fixed-width numbers, so the highest code is also the last one in text order.
        var last = await dbContext.Employees.IgnoreQueryFilters()
            .Where(employee => employee.EmployeeCode.StartsWith(CodePrefix))
            .MaxAsync(employee => (string?)employee.EmployeeCode, cancellationToken);
        var number = last is null ? 0 : int.Parse(last.AsSpan(CodePrefix.Length), CultureInfo.InvariantCulture);
        return CodePrefix + (number + 1).ToString(CodeNumberFormat, CultureInfo.InvariantCulture);
    }
}
