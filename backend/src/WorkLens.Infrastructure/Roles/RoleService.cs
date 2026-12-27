using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Application.Roles;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Roles;

/// <summary>Creates, changes and deletes roles. Every write runs one at a time inside a transaction.</summary>
public sealed class RoleService(
    WorkLensDbContext dbContext,
    IPermissionLookup permissionLookup,
    TimeProvider timeProvider) : IRoleService
{
    public async Task<IReadOnlyList<RoleSummary>> ListAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Roles.AsNoTracking()
            .OrderByDescending(role => role.IsSystemProtected)
            .ThenBy(role => role.Name)
            .Select(role => new RoleSummary
            {
                Id = role.Id,
                Code = role.Code,
                Name = role.Name,
                Description = role.Description,
                PermissionCount = role.RolePermissions.Count,
                EmployeeCount = dbContext.EmployeeRoles.Count(held => held.RoleId == role.Id),
                IsSystem = role.IsSystemProtected,
                // Who fills a one-person role, so that nobody else is offered it.
                HolderName = role.IsSingleHolder
                    ? dbContext.EmployeeRoles.Where(held => held.RoleId == role.Id && held.Employee.IsActive)
                        .Select(held => held.Employee.DisplayName).FirstOrDefault()
                    : null,
            })
            .ToListAsync(cancellationToken);

    public async Task<RoleDetail> GetAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var role = await LoadAsync(roleId, cancellationToken);
        var holders = await dbContext.EmployeeRoles.CountAsync(held => held.RoleId == roleId, cancellationToken);
        return new RoleDetail
        {
            Id = role.Id,
            Code = role.Code,
            Name = role.Name,
            Description = role.Description,
            IsSystem = role.IsSystemProtected,
            IsSingleHolder = role.IsSingleHolder,
            EmployeeCount = holders,
            PermissionCodes = CodesOf(role),
            Version = Convert.ToBase64String(role.RowVersion),
        };
    }

    public async Task<RoleDetail> CreateAsync(
        Guid callerId,
        RoleInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = RoleRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockRoleWritesAsync(cancellationToken);
        await EnsureRoomAsync(cancellationToken);
        await EnsureNameFreeAsync(valid.Name!, null, cancellationToken);
        await EnsureCanGrantAsync(callerId, valid.PermissionCodes!, cancellationToken);

        var role = new Role
        {
            Name = valid.Name!,
            Description = valid.Description!,
            Code = await NewCodeAsync(valid.Name!, cancellationToken),
            IsSingleHolder = valid.IsSingleHolder,
        };
        dbContext.Roles.Add(role);
        await GrantAsync(role.Id, valid.PermissionCodes!, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(role.Id, cancellationToken);
    }

    public async Task<RoleDetail> UpdateAsync(
        Guid callerId,
        Guid roleId,
        string version,
        RoleInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = RoleRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockRoleWritesAsync(cancellationToken);
        var role = await LoadForChangeAsync(roleId, version, cancellationToken);
        await EnsureNameFreeAsync(valid.Name!, roleId, cancellationToken);
        var added = valid.PermissionCodes!.Except(CodesOf(role), StringComparer.Ordinal).ToList();
        await EnsureCanGrantAsync(callerId, added, cancellationToken);

        if (valid.IsSingleHolder && !role.IsSingleHolder)
        {
            await EnsureAtMostOneHolderAsync(roleId, cancellationToken);
        }

        role.Name = valid.Name!;
        role.Description = valid.Description!;
        role.IsSingleHolder = valid.IsSingleHolder;
        role.PermissionVersion++;
        var holders = await ReplacePermissionsAsync(role, valid.PermissionCodes!, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await EnsureSomeoneManagesRolesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        holders.ForEach(permissionLookup.InvalidateEmployee);
        return await GetAsync(roleId, cancellationToken);
    }

    public async Task DeleteAsync(Guid roleId, string version, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockRoleWritesAsync(cancellationToken);
        var role = await LoadForChangeAsync(roleId, version, cancellationToken);
        if (await dbContext.EmployeeRoles.AnyAsync(held => held.RoleId == roleId, cancellationToken))
        {
            throw new DomainException(ErrorCodes.RoleInUse);
        }

        role.MarkDeleted(deletedByUserId: null, timeProvider.GetUtcNow().UtcDateTime);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task EnsureAtMostOneHolderAsync(Guid roleId, CancellationToken cancellationToken)
    {
        var holders = await dbContext.EmployeeRoles
            .CountAsync(held => held.RoleId == roleId && held.Employee.IsActive, cancellationToken);
        if (holders > 1)
        {
            throw new DomainException(ErrorCodes.EmpRoleTaken);
        }
    }

    private static List<string> CodesOf(Role role) =>
        role.RolePermissions.Select(grant => grant.Permission.Code).Order(StringComparer.Ordinal).ToList();

    private async Task<Role> LoadAsync(Guid roleId, CancellationToken cancellationToken) =>
        await dbContext.Roles
            .Include(role => role.RolePermissions)
            .ThenInclude(grant => grant.Permission)
            .SingleOrDefaultAsync(role => role.Id == roleId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.RoleNotFound);

    private async Task<Role> LoadForChangeAsync(Guid roleId, string version, CancellationToken cancellationToken)
    {
        var role = await LoadAsync(roleId, cancellationToken);
        if (role.IsSystemProtected)
        {
            throw new DomainException(ErrorCodes.RoleSystemProtected);
        }

        var current = Convert.ToBase64String(role.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? role
            : throw DomainException.ConcurrencyConflict(current);
    }

    // Holding one shared row until commit keeps the name, limit and last-manager checks true.
    private Task<int> LockRoleWritesAsync(CancellationToken cancellationToken) =>
        dbContext.Permissions
            .Where(permission => permission.Code == PermissionCatalog.RolesManage)
            .ExecuteUpdateAsync(
                update => update.SetProperty(permission => permission.GroupName, permission => permission.GroupName),
                cancellationToken);

    private async Task EnsureRoomAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Roles.CountAsync(cancellationToken) >= RoleRules.MaxRoles)
        {
            throw new DomainException(ErrorCodes.RoleLimitReached);
        }
    }

    private async Task EnsureNameFreeAsync(string name, Guid? ownId, CancellationToken cancellationToken)
    {
        // The column collation ignores case, so this comparison does too.
        if (await dbContext.Roles.AnyAsync(role => role.Name == name && role.Id != ownId, cancellationToken))
        {
            throw new DomainException(ErrorCodes.RoleNameDuplicate);
        }
    }

    private async Task EnsureCanGrantAsync(
        Guid callerId,
        IReadOnlyList<string> added,
        CancellationToken cancellationToken)
    {
        var caller = await permissionLookup.GetAccessSnapshotAsync(callerId, cancellationToken);
        var unheld = added.Where(code => caller?.Permissions.Contains(code) != true).ToList();
        if (unheld.Count > 0)
        {
            throw DomainException.ForField(ErrorCodes.RoleCannotGrantUnheld, RoleRules.PermissionsField, unheld);
        }
    }

    private async Task<string> NewCodeAsync(string name, CancellationToken cancellationToken)
    {
        var slug = RoleCode.From(name);
        var taken = await dbContext.Roles.IgnoreQueryFilters()
            .Where(role => role.Code.StartsWith(slug))
            .Select(role => role.Code)
            .ToListAsync(cancellationToken);
        return RoleCode.FirstFree(slug, taken);
    }

    private async Task GrantAsync(Guid roleId, IReadOnlyList<string> codes, CancellationToken cancellationToken)
    {
        var ids = await dbContext.Permissions
            .Where(permission => codes.Contains(permission.Code))
            .Select(permission => permission.Id)
            .ToListAsync(cancellationToken);
        dbContext.RolePermissions.AddRange(ids.Select(id => new RolePermissionGrant { RoleId = roleId, PermissionId = id }));
    }

    /// <summary>Returns the holders whose access changed, after moving each to a new permission version.</summary>
    private async Task<List<Guid>> ReplacePermissionsAsync(
        Role role,
        IReadOnlyList<string> codes,
        CancellationToken cancellationToken)
    {
        var held = CodesOf(role);
        var removed = role.RolePermissions.Where(grant => !codes.Contains(grant.Permission.Code, StringComparer.Ordinal)).ToList();
        var added = codes.Except(held, StringComparer.Ordinal).ToList();
        if (removed.Count == 0 && added.Count == 0)
        {
            return [];
        }

        dbContext.RolePermissions.RemoveRange(removed);
        await GrantAsync(role.Id, added, cancellationToken);
        var holders = dbContext.Employees.Where(
            employee => dbContext.EmployeeRoles.Any(link => link.RoleId == role.Id && link.EmployeeId == employee.Id));
        await holders.ExecuteUpdateAsync(
            update => update.SetProperty(employee => employee.PermissionVersion, employee => employee.PermissionVersion + 1),
            cancellationToken);
        return await holders.Select(employee => employee.Id).ToListAsync(cancellationToken);
    }

    private async Task EnsureSomeoneManagesRolesAsync(CancellationToken cancellationToken)
    {
        var isManaged = await dbContext.Employees.AnyAsync(
            employee => employee.IsActive && employee.EmployeeRoles.Any(held =>
                held.Role.RolePermissions.Any(grant => grant.Permission.Code == PermissionCatalog.RolesManage)),
            cancellationToken);
        if (!isManaged)
        {
            throw new DomainException(ErrorCodes.RoleLastRoleManager);
        }
    }
}
