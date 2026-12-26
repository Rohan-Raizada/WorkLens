using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Teams;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Teams;

/// <summary>Moves employees in and out of teams.</summary>
public sealed class TeamMemberService(WorkLensDbContext dbContext, AccountAccess access) : ITeamMemberService
{
    public async Task<IReadOnlyList<TeamMember>> ListAsync(Guid teamId, CancellationToken cancellationToken = default)
    {
        await TeamAsync(teamId, cancellationToken);
        return await dbContext.Employees.AsNoTracking()
            .Where(employee => employee.TeamId == teamId && employee.IsActive)
            .OrderBy(employee => employee.DisplayName)
            .Select(employee => new TeamMember(
                employee.Id, employee.EmployeeCode, employee.DisplayName, employee.Email, employee.JoinDate))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TeamCandidate>> CandidatesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Employees.AsNoTracking()
            .Where(employee => employee.IsActive)
            .OrderBy(employee => employee.DisplayName)
            .Select(employee => new TeamCandidate(
                employee.Id,
                employee.DisplayName,
                employee.TeamId,
                dbContext.Teams.Where(team => team.Id == employee.TeamId).Select(team => team.Name).FirstOrDefault()))
            .ToListAsync(cancellationToken);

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

        var employees = await dbContext.Employees
            .Where(employee => ids.Contains(employee.Id) && employee.IsActive)
            .ToListAsync(cancellationToken);
        if (employees.Count != ids.Count)
        {
            throw new DomainException(ErrorCodes.TeamMemberInvalid);
        }

        var result = await MoveAsync(teamId, employees, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<bool> RemoveAsync(
        Guid teamId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var team = await TeamAsync(teamId, cancellationToken);
        var employee = await dbContext.Employees.SingleOrDefaultAsync(
            entry => entry.Id == employeeId && entry.TeamId == teamId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        employee.TeamId = null;
        var wasLead = team.LeadId == employeeId;
        if (wasLead)
        {
            team.LeadId = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return wasLead;
    }

    private async Task<MembersAdded> MoveAsync(
        Guid teamId,
        List<Employee> employees,
        CancellationToken cancellationToken)
    {
        var joining = employees.Where(employee => employee.TeamId != teamId).ToList();
        var moved = joining.Where(employee => employee.TeamId is not null)
            .Select(employee => new MovedMember(employee.Id, employee.TeamId!.Value))
            .ToList();
        var movedIds = moved.Select(entry => (Guid?)entry.EmployeeId).ToList();
        var lostLead = await dbContext.Teams.Where(team => movedIds.Contains(team.LeadId))
            .ToListAsync(cancellationToken);
        lostLead.ForEach(team => team.LeadId = null);
        joining.ForEach(employee => employee.TeamId = teamId);
        return new MembersAdded(
            [.. joining.Select(employee => employee.Id)],
            moved,
            [.. employees.Except(joining).Select(employee => employee.Id)]);
    }

    private async Task<Team> TeamAsync(Guid teamId, CancellationToken cancellationToken) =>
        await dbContext.Teams.SingleOrDefaultAsync(team => team.Id == teamId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);
}
