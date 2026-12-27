using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Teams;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Teams;

/// <summary>Puts employees in teams and takes them out. A person can be in several teams.</summary>
public sealed class TeamMemberService(WorkLensDbContext dbContext, AccountAccess access) : ITeamMemberService
{
    public async Task<IReadOnlyList<TeamMember>> ListAsync(Guid teamId, CancellationToken cancellationToken = default)
    {
        await TeamAsync(teamId, cancellationToken);
        var members = await dbContext.Employees.AsNoTracking()
            .Where(employee => employee.IsActive && dbContext.TeamMemberships.Any(
                membership => membership.TeamId == teamId && membership.EmployeeId == employee.Id))
            .OrderBy(employee => employee.DisplayName)
            .Select(employee => new
            {
                Person = employee,
                Roles = employee.EmployeeRoles.Select(held => held.Role.Name).ToList(),
            })
            .ToListAsync(cancellationToken);
        return
        [
            .. members.Select(entry => new TeamMember(
                entry.Person.Id, entry.Person.EmployeeCode, entry.Person.DisplayName, entry.Person.Email,
                entry.Person.JoinDate, string.Join(", ", entry.Roles.Order(StringComparer.Ordinal)))),
        ];
    }

    public async Task<IReadOnlyList<TeamCandidate>> CandidatesAsync(CancellationToken cancellationToken = default)
    {
        // Someone who only administers the system is not part of any team.
        var people = await dbContext.Employees.AsNoTracking()
            .Where(employee => employee.IsActive
                && (!employee.EmployeeRoles.Any() || employee.EmployeeRoles.Any(held => !held.Role.IsSystemProtected)))
            .OrderBy(employee => employee.DisplayName)
            .Select(employee => new
            {
                employee.Id,
                employee.DisplayName,
                CanLead = employee.EmployeeRoles.Any(held => !held.Role.IsSystemProtected && held.Role.Code != "admin-hr"
                    && held.Role.RolePermissions.Any(grant => grant.Permission.Code == PermissionCatalog.LeavesApprove)),
            })
            .ToListAsync(cancellationToken);
        var memberships = (await dbContext.TeamMemberships.AsNoTracking().ToListAsync(cancellationToken))
            .ToLookup(membership => membership.EmployeeId, membership => membership.TeamId);
        return [.. people.Select(person => new TeamCandidate(person.Id, person.DisplayName, [.. memberships[person.Id]], person.CanLead))];
    }

    public async Task<MembersAdded> AddAsync(
        Guid teamId,
        MembersInput input,
        CancellationToken cancellationToken = default)
    {
        var ids = TeamRules.ValidateMembers(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var team = await TeamAsync(teamId, cancellationToken);
        if (!team.IsActive)
        {
            throw new DomainException(ErrorCodes.EmpTeamInvalid);
        }

        var active = await dbContext.Employees
            .CountAsync(employee => ids.Contains(employee.Id) && employee.IsActive, cancellationToken);
        if (active != ids.Count)
        {
            throw new DomainException(ErrorCodes.TeamMemberInvalid);
        }

        var current = await dbContext.TeamMemberships.Where(membership => membership.TeamId == teamId)
            .Select(membership => membership.EmployeeId)
            .ToListAsync(cancellationToken);
        var joining = ids.Except(current).ToList();
        dbContext.TeamMemberships.AddRange(joining.Select(id => new TeamMembership { TeamId = teamId, EmployeeId = id }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new MembersAdded(joining, [.. ids.Except(joining)]);
    }

    public async Task<bool> RemoveAsync(
        Guid teamId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var team = await TeamAsync(teamId, cancellationToken);
        var membership = await dbContext.TeamMemberships.SingleOrDefaultAsync(
            entry => entry.TeamId == teamId && entry.EmployeeId == employeeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        dbContext.TeamMemberships.Remove(membership);
        var wasLead = team.LeadId == employeeId;
        if (wasLead)
        {
            team.LeadId = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return wasLead;
    }

    private async Task<Team> TeamAsync(Guid teamId, CancellationToken cancellationToken) =>
        await dbContext.Teams.SingleOrDefaultAsync(team => team.Id == teamId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);
}
