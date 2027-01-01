using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Application.Security;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence;

/// <summary>
/// Minimal, idempotent database seed per decisions A7 and A10:
/// synchronizes the permission catalog, ensures the protected System Administrator role holds
/// every permission, and optionally creates the bootstrap administrator when configured via secrets.
/// Editable starter roles are created once; no business reference data is seeded.
/// </summary>
public sealed class DatabaseSeeder(
    WorkLensDbContext dbContext,
    IPasswordHasher passwordHasher,
    IOptions<DatabaseSeedOptions> options,
    TimeProvider timeProvider)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var permissionsByCode = await SyncPermissionsAsync(cancellationToken);
        var administratorRole = await EnsureSystemAdministratorRoleAsync(permissionsByCode.Values, cancellationToken);
        await EnsureStarterRolesAsync(permissionsByCode, cancellationToken);
        await GrantHrApprovalsOnceAsync(permissionsByCode, cancellationToken);
        await GrantManagerOwnershipOnceAsync(permissionsByCode, cancellationToken);
        await EnsureBootstrapAdministratorAsync(administratorRole, cancellationToken);
    }

    /// <summary>
    /// Each starter role is created once. Its code is looked for among deleted roles too, so an
    /// administrator's renames, permission changes and deletions all survive a restart.
    /// </summary>
    private async Task EnsureStarterRolesAsync(
        Dictionary<string, PermissionEntry> permissions,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Roles.IgnoreQueryFilters().ToListAsync(cancellationToken);
        var missing = StarterRoles.All.Where(starter => !existing.Any(role =>
            string.Equals(role.Code, starter.Code, StringComparison.Ordinal)
            || (!role.IsDeleted && string.Equals(role.Name, starter.Name, StringComparison.OrdinalIgnoreCase))));

        foreach (var starter in missing)
        {
            var role = new Role { Code = starter.Code, Name = starter.Name, Description = starter.Description };
            dbContext.Roles.Add(role);
            dbContext.RolePermissions.AddRange(starter.PermissionCodes.Select(
                code => new RolePermissionGrant { RoleId = role.Id, PermissionId = permissions[code].Id }));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Admin/HR roles created before HR could approve leave and timesheets get those two permissions once;
    /// an administrator may take them away again.
    /// </summary>
    private async Task GrantHrApprovalsOnceAsync(Dictionary<string, PermissionEntry> permissions, CancellationToken cancellationToken)
    {
        const string marker = "seed.hrApprovals";
        if (await dbContext.SystemSettings.AnyAsync(setting => setting.Key == marker, cancellationToken))
        {
            return;
        }

        var role = await dbContext.Roles.Include(existing => existing.RolePermissions)
            .FirstOrDefaultAsync(existing => existing.Code == "admin-hr", cancellationToken);
        if (role is not null)
        {
            var held = role.RolePermissions.Select(grant => grant.PermissionId).ToHashSet();
            var missing = new[] { PermissionCatalog.LeavesApprove, PermissionCatalog.TimesheetsApprove }
                .Select(code => permissions[code].Id).Where(id => !held.Contains(id));
            dbContext.RolePermissions.AddRange(missing.Select(id => new RolePermissionGrant { RoleId = role.Id, PermissionId = id }));
        }

        dbContext.SystemSettings.Add(new SystemSetting { Key = marker, Value = "true" });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Manager and HR roles that still manage projects gain ownership, a newer permission, once.</summary>
    private async Task GrantManagerOwnershipOnceAsync(Dictionary<string, PermissionEntry> permissions, CancellationToken cancellationToken)
    {
        const string marker = "seed.managerOwnership";
        if (await dbContext.SystemSettings.AnyAsync(setting => setting.Key == marker, cancellationToken))
        {
            return;
        }

        var ownership = permissions[PermissionCatalog.ProjectsOwn].Id;
        var roles = await dbContext.Roles
            .Where(role => (role.Code == "manager" || role.Code == "admin-hr")
                && dbContext.RolePermissions.Any(grant => grant.RoleId == role.Id && grant.PermissionId == permissions[PermissionCatalog.ProjectsManage].Id)
                && !dbContext.RolePermissions.Any(grant => grant.RoleId == role.Id && grant.PermissionId == ownership))
            .Select(role => role.Id)
            .ToListAsync(cancellationToken);
        dbContext.RolePermissions.AddRange(roles.Select(id => new RolePermissionGrant { RoleId = id, PermissionId = ownership }));
        dbContext.SystemSettings.Add(new SystemSetting { Key = marker, Value = "true" });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<Dictionary<string, PermissionEntry>> SyncPermissionsAsync(CancellationToken cancellationToken)
    {
        var existing = await dbContext.Permissions.ToDictionaryAsync(
            permission => permission.Code,
            StringComparer.Ordinal,
            cancellationToken);

        foreach (var definition in PermissionCatalog.All)
        {
            if (existing.TryGetValue(definition.Code, out var permission))
            {
                permission.GroupName = definition.GroupName;
                permission.Description = definition.Description;
                continue;
            }

            var created = new PermissionEntry
            {
                Code = definition.Code,
                GroupName = definition.GroupName,
                Description = definition.Description,
            };

            dbContext.Permissions.Add(created);
            existing[created.Code] = created;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return existing;
    }

    private async Task<Role> EnsureSystemAdministratorRoleAsync(
        IEnumerable<PermissionEntry> allPermissions,
        CancellationToken cancellationToken)
    {
        var role = await dbContext.Roles
            .Include(existing => existing.RolePermissions)
            .FirstOrDefaultAsync(
                existing => existing.Name == SystemRoleNames.SystemAdministrator,
                cancellationToken);

        if (role is null)
        {
            role = new Role
            {
                Name = SystemRoleNames.SystemAdministrator,
                Code = SystemRoleNames.SystemAdministratorCode,
                Description = "Protected role automatically granted every permission.",
                IsSystemProtected = true,
            };
            dbContext.Roles.Add(role);
        }

        var existingPermissionIds = role.RolePermissions
            .Select(grant => grant.PermissionId)
            .ToHashSet();

        var missingPermissions = allPermissions.Where(permission => !existingPermissionIds.Contains(permission.Id));
        foreach (var permission in missingPermissions)
        {
            dbContext.RolePermissions.Add(new RolePermissionGrant
            {
                RoleId = role.Id,
                PermissionId = permission.Id,
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return role;
    }

    private async Task EnsureBootstrapAdministratorAsync(Role administratorRole, CancellationToken cancellationToken)
    {
        var seed = options.Value;
        if (string.IsNullOrWhiteSpace(seed.AdminEmail) || string.IsNullOrWhiteSpace(seed.AdminPassword))
        {
            return;
        }

        var normalizedEmail = seed.AdminEmail.Trim().ToLowerInvariant();
        var exists = await dbContext.Employees.AnyAsync(
            employee => employee.Email == normalizedEmail,
            cancellationToken);

        if (exists)
        {
            return;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var administrator = new Employee
        {
            EmployeeCode = seed.AdminEmployeeCode.Trim(),
            Email = normalizedEmail,
            DisplayName = seed.AdminDisplayName.Trim(),
            PasswordHash = passwordHasher.HashPassword(seed.AdminPassword),
            MustChangePassword = true,
            IsActive = true,
            JoinDate = today,
        };

        dbContext.Employees.Add(administrator);
        dbContext.EmployeeRoles.Add(new EmployeeRole
        {
            EmployeeId = administrator.Id,
            RoleId = administratorRole.Id,
            Scope = RoleAssignmentScope.Organization,
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
