using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Teams;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Teams;

/// <summary>Reads and changes teams, one write at a time inside a transaction.</summary>
public sealed class TeamService(WorkLensDbContext dbContext, AccountAccess access) : ITeamService
{
    public async Task<IReadOnlyList<TeamSummary>> ListAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var teams = await dbContext.Teams.AsNoTracking()
            .Where(team => includeInactive || team.IsActive)
            .OrderBy(team => team.Name)
            .ToListAsync(cancellationToken);
        return await SummariesAsync(teams, cancellationToken);
    }

    public async Task<TeamSummary> GetAsync(Guid teamId, CancellationToken cancellationToken = default)
    {
        var team = await dbContext.Teams.AsNoTracking()
            .SingleOrDefaultAsync(entry => entry.Id == teamId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        return (await SummariesAsync([team], cancellationToken))[0];
    }

    public async Task<TeamSummary> CreateAsync(TeamInput input, CancellationToken cancellationToken = default)
    {
        var valid = TeamRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        await EnsureNameFreeAsync(valid.Name!, ownId: null, cancellationToken);
        var team = new Team { Name = valid.Name!, Description = valid.Description };
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync(cancellationToken);
        await SetLeadAsync(team, valid.LeadId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(team.Id, cancellationToken);
    }

    public async Task<TeamSummary> UpdateAsync(
        Guid teamId,
        string version,
        TeamInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = TeamRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var team = await dbContext.Teams.SingleOrDefaultAsync(entry => entry.Id == teamId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(team.RowVersion);
        if (!string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }

        await EnsureNameFreeAsync(valid.Name!, teamId, cancellationToken);
        await SetActiveAsync(team, valid.IsActive ?? team.IsActive, cancellationToken);
        team.Name = valid.Name!;
        team.Description = valid.Description;
        await SetLeadAsync(team, valid.LeadId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(teamId, cancellationToken);
    }

    private async Task SetActiveAsync(Team team, bool isActive, CancellationToken cancellationToken)
    {
        if (team.IsActive && !isActive)
        {
            var hasMembers = await dbContext.Employees.AnyAsync(
                employee => employee.IsActive && dbContext.TeamMemberships.Any(
                    membership => membership.TeamId == team.Id && membership.EmployeeId == employee.Id),
                cancellationToken);
            if (hasMembers)
            {
                throw new DomainException(ErrorCodes.TeamHasMembers);
            }
        }

        team.IsActive = isActive;
    }

    /// <summary>The lead is always a member, so choosing one adds them to the team.</summary>
    private async Task SetLeadAsync(Team team, Guid? leadId, CancellationToken cancellationToken)
    {
        if (leadId is not { } chosen)
        {
            team.LeadId = null;
            return;
        }

        var lead = await dbContext.Employees
            .SingleOrDefaultAsync(entry => entry.Id == chosen && entry.IsActive, cancellationToken);
        if (lead is null || !team.IsActive)
        {
            throw new DomainException(ErrorCodes.TeamLeadInvalid);
        }

        var isMember = await dbContext.TeamMemberships.AnyAsync(
            membership => membership.TeamId == team.Id && membership.EmployeeId == chosen, cancellationToken);
        if (!isMember)
        {
            dbContext.TeamMemberships.Add(new TeamMembership { TeamId = team.Id, EmployeeId = chosen });
        }

        team.LeadId = chosen;
    }

    private async Task EnsureNameFreeAsync(string name, Guid? ownId, CancellationToken cancellationToken)
    {
        // The column collation ignores case.
        var isTaken = await dbContext.Teams.AnyAsync(
            team => team.Name == name && team.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.TeamNameDuplicate);
        }
    }

    private async Task<IReadOnlyList<TeamSummary>> SummariesAsync(
        IReadOnlyList<Team> teams,
        CancellationToken cancellationToken)
    {
        var ids = teams.Select(team => team.Id).ToList();
        var members = await (
            from membership in dbContext.TeamMemberships
            join employee in dbContext.Employees on membership.EmployeeId equals employee.Id
            where employee.IsActive && ids.Contains(membership.TeamId)
            select new { employee.Id, membership.TeamId, employee.DisplayName })
            .ToListAsync(cancellationToken);
        return
        [
            .. teams.Select(team => new TeamSummary(
                team.Id,
                team.Name,
                team.Description,
                team.LeadId,
                members.Find(member => member.Id == team.LeadId)?.DisplayName,
                team.IsActive,
                members.Count(member => member.TeamId == team.Id),
                Convert.ToBase64String(team.RowVersion))),
        ];
    }
}
