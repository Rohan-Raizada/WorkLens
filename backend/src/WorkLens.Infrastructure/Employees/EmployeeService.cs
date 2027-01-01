using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Creates accounts and resets their passwords. A caller can only act on access they hold, apart from work permissions.</summary>
public sealed class EmployeeService(
    WorkLensDbContext dbContext,
    AccountAccess access,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider) : IEmployeeService
{
    private const string CodePrefix = "EMP";
    private const string CodeNumberFormat = "D5";

    public async Task<PagedResult<EmployeeSummary>> ListAsync(
        PageRequest page,
        EmployeeQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        var validation = page.Validate();
        if (validation.IsFailure)
        {
            throw new DomainException(validation.Error.Code);
        }

        var found = Matching(EmployeeSearchRules.Validate(query ?? new EmployeeQuery()));
        var items = await Summaries(Sorted(found, query?.Sort))
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);
        var total = await found.CountAsync(cancellationToken);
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
        await access.LockWritesAsync(cancellationToken);
        await access.EnsureOfficeValidAsync(valid.OfficeId, isRequired: true, cancellationToken);
        await access.EnsureEmailFreeAsync(valid.Email!, ownId: null, cancellationToken);
        await EnsureTeamValidAsync(valid.TeamId, cancellationToken);
        await access.EnsureRolesAssignableAsync(callerId, valid.RoleIds!, cancellationToken);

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
        await access.LockWritesAsync(cancellationToken);
        var employee = await dbContext.Employees.SingleOrDefaultAsync(entry => entry.Id == employeeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        await access.EnsureAccountNotAboveCallerAsync(callerId, employeeId, cancellationToken);
        if (!employee.IsActive)
        {
            throw new DomainException(ErrorCodes.EmpNotActive);
        }

        var password = TemporaryPassword.Generate();
        await ReplacePasswordAsync(employee, password, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        access.Forget(employeeId);
        return new TemporaryCredential(employee.Id, employee.EmployeeCode, employee.Email, password);
    }

    private IQueryable<Employee> Matching(EmployeeQuery query)
    {
        var found = dbContext.Employees.AsNoTracking();
        if (!string.Equals(query.Status, EmployeeSearchRules.All, StringComparison.Ordinal))
        {
            var isActive = string.Equals(query.Status, EmployeeSearchRules.Active, StringComparison.Ordinal);
            found = found.Where(employee => employee.IsActive == isActive);
        }

        if (query.Search is { } text)
        {
            // The column collation ignores case.
            found = found.Where(employee => employee.DisplayName.Contains(text)
                || employee.Email.Contains(text)
                || employee.EmployeeCode.Contains(text)
                || employee.PreferredName!.Contains(text));
        }

        if (query.TeamId is { } teamId)
        {
            found = found.Where(employee => dbContext.TeamMemberships.Any(
                membership => membership.TeamId == teamId && membership.EmployeeId == employee.Id));
        }

        if (query.VisibleIds is { } visible)
        {
            found = found.Where(employee => visible.Contains(employee.Id));
        }

        if (query.ManagerId is { } managerId)
        {
            found = found.Where(employee => dbContext.EmployeeManagerAssignments.Any(
                line => line.EmployeeId == employee.Id && line.ManagerId == managerId && line.EffectiveTo == null));
        }

        return query.RoleId is { } roleId
            ? found.Where(employee => employee.EmployeeRoles.Any(held => held.RoleId == roleId))
            : found;
    }

    private IOrderedQueryable<Employee> Sorted(IQueryable<Employee> employees, string? sort)
    {
        var parts = (sort ?? EmployeeSearchRules.DefaultSort).Split(':');
        var descending = string.Equals(parts[^1], "desc", StringComparison.Ordinal);
        var ordered = parts[0] switch
        {
            "employeeCode" => Order(employees, employee => employee.EmployeeCode, descending),
            "email" => Order(employees, employee => employee.Email, descending),
            "status" => Order(employees, employee => employee.IsActive, descending),
            "joiningDate" => Order(employees, employee => employee.JoinDate, descending),
            "team" => Order(
                employees,
                employee => dbContext.Teams
                    .Where(team => dbContext.TeamMemberships.Any(membership => membership.TeamId == team.Id && membership.EmployeeId == employee.Id))
                    .Min(team => team.Name),
                descending),
            _ => Order(employees, employee => employee.DisplayName, descending),
        };
        return ordered.ThenBy(employee => employee.Id);
    }

    private static IOrderedQueryable<Employee> Order<TKey>(
        IQueryable<Employee> employees,
        System.Linq.Expressions.Expression<Func<Employee, TKey>> key,
        bool descending) =>
        descending ? employees.OrderByDescending(key) : employees.OrderBy(key);

    private IQueryable<EmployeeSummary> Summaries(IQueryable<Employee> employees) =>
        employees
            .Select(employee => new EmployeeSummary
            {
                Id = employee.Id,
                EmployeeCode = employee.EmployeeCode,
                DisplayName = employee.DisplayName,
                Email = employee.Email,
                IsActive = employee.IsActive,
                PasswordChangePending = employee.MustChangePassword,
                ManagerName = dbContext.EmployeeManagerAssignments
                    .Where(line => line.EmployeeId == employee.Id && line.EffectiveTo == null)
                    .Join(dbContext.Employees, line => line.ManagerId, person => person.Id, (_, person) => person.DisplayName)
                    .FirstOrDefault(),
                TeamNames = dbContext.Teams
                    .Where(team => dbContext.TeamMemberships.Any(membership => membership.TeamId == team.Id && membership.EmployeeId == employee.Id))
                    .Select(team => team.Name)
                    .OrderBy(name => name)
                    .ToList(),
                Roles = employee.EmployeeRoles.Select(held => held.Role.Name).OrderBy(name => name).ToList(),
            });

    private async Task EnsureTeamValidAsync(Guid? teamId, CancellationToken cancellationToken)
    {
        var isValid = teamId is not { } chosen
            || await dbContext.Teams.AnyAsync(team => team.Id == chosen && team.IsActive, cancellationToken);
        if (!isValid)
        {
            throw new DomainException(ErrorCodes.EmpTeamInvalid);
        }
    }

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
            OfficeId = input.OfficeId,
            JoinDate = input.JoiningDate!.Value,
        };
        dbContext.Employees.Add(employee);
        if (input.TeamId is { } teamId)
        {
            dbContext.TeamMemberships.Add(new TeamMembership { TeamId = teamId, EmployeeId = employee.Id });
        }

        dbContext.EmployeeRoles.AddRange(input.RoleIds!.Select(
            roleId => new EmployeeRole { EmployeeId = employee.Id, RoleId = roleId }));
        return employee;
    }

    private async Task ReplacePasswordAsync(Employee employee, string password, CancellationToken cancellationToken)
    {
        await PasswordHistory.RememberAsync(dbContext, employee, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        employee.PasswordHash = passwordHasher.HashPassword(password);
        employee.MustChangePassword = true;
        employee.FailedLoginCount = 0;
        employee.LockedOutUntilUtc = null;
        employee.PermissionVersion++;

        await access.EndSessionsAsync(employee.Id, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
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
