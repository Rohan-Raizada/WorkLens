using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence;

/// <summary>Primary EF Core database context for WorkLens with global soft-delete filters and modular entity mappings.</summary>
public sealed class WorkLensDbContext(DbContextOptions<WorkLensDbContext> options) : DbContext(options)
{
    public DbSet<PermissionEntry> Permissions => Set<PermissionEntry>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RolePermissionGrant> RolePermissions => Set<RolePermissionGrant>();

    public DbSet<Office> Offices => Set<Office>();

    public DbSet<WorkCategory> WorkCategories => Set<WorkCategory>();

    public DbSet<TeamMembership> TeamMemberships => Set<TeamMembership>();

    public DbSet<ActivityType> ActivityTypes => Set<ActivityType>();

    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    public DbSet<ProjectStatusHistory> ProjectStatusHistory => Set<ProjectStatusHistory>();

    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();

    public DbSet<LeaveTypeEntitlement> LeaveTypeEntitlements => Set<LeaveTypeEntitlement>();

    public DbSet<BlockerType> BlockerTypes => Set<BlockerType>();

    public DbSet<Holiday> Holidays => Set<Holiday>();

    public DbSet<OfficeWeekOff> OfficeWeekOffs => Set<OfficeWeekOff>();

    public DbSet<Team> Teams => Set<Team>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<EmployeeRole> EmployeeRoles => Set<EmployeeRole>();

    public DbSet<EmployeeRoleOffice> EmployeeRoleOffices => Set<EmployeeRoleOffice>();

    public DbSet<EmployeeManagerAssignment> EmployeeManagerAssignments => Set<EmployeeManagerAssignment>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WorkLensDbContext).Assembly);
        SoftDeleteQueryFilter.ApplyToAll(modelBuilder);
    }
}
