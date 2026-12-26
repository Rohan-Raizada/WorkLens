using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Teams;
using WorkLens.Domain.Constants;

namespace WorkLens.Api.Teams;

/// <summary>Who belongs to a team (EMP-05).</summary>
[ApiController]
[Route("api/v1/teams")]
public sealed class TeamMembersController(ITeamMemberService members) : ControllerBase
{
    private const string WarningsHeader = "X-Warnings";
    private const string LeadCleared = "TEAM_LEAD_CLEARED";

    [HttpGet("candidates")]
    [HasPermission(PermissionCatalog.TeamsManage)]
    public async Task<IActionResult> CandidatesAsync(CancellationToken cancellationToken) =>
        Ok(await members.CandidatesAsync(cancellationToken));

    [HttpGet("{teamId:guid}/members")]
    [HasPermission(PermissionCatalog.EmployeesView)]
    public async Task<IActionResult> ListAsync(Guid teamId, CancellationToken cancellationToken) =>
        Ok(await members.ListAsync(teamId, cancellationToken));

    [HttpPost("{teamId:guid}/members")]
    [HasPermission(PermissionCatalog.TeamsManage)]
    public async Task<IActionResult> AddAsync(
        Guid teamId,
        [FromBody] MembersInput input,
        CancellationToken cancellationToken) =>
        Ok(await members.AddAsync(teamId, input, cancellationToken));

    [HttpDelete("{teamId:guid}/members/{employeeId:guid}")]
    [HasPermission(PermissionCatalog.TeamsManage)]
    public async Task<IActionResult> RemoveAsync(
        Guid teamId,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        if (await members.RemoveAsync(teamId, employeeId, cancellationToken))
        {
            Response.Headers[WarningsHeader] = LeadCleared;
        }

        return NoContent();
    }
}
