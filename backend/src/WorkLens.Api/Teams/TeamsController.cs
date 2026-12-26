using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Teams;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Teams;

/// <summary>Teams (EMP-05). Reading needs employees.view; changes need teams.manage.</summary>
[ApiController]
[Route("api/v1/teams")]
public sealed class TeamsController(ITeamService teams) : ControllerBase
{
    [HttpGet]
    [HasPermission(PermissionCatalog.EmployeesView)]
    public async Task<IActionResult> ListAsync(
        [FromQuery] bool? includeInactive,
        CancellationToken cancellationToken) =>
        Ok(await teams.ListAsync(includeInactive == true, cancellationToken));

    [HttpGet("{teamId:guid}")]
    [HasPermission(PermissionCatalog.EmployeesView)]
    public async Task<IActionResult> GetAsync(Guid teamId, CancellationToken cancellationToken) =>
        Ok(await teams.GetAsync(teamId, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.TeamsManage)]
    public async Task<IActionResult> CreateAsync([FromBody] TeamInput input, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await teams.CreateAsync(input, cancellationToken));

    [HttpPut("{teamId:guid}")]
    [HasPermission(PermissionCatalog.TeamsManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid teamId,
        [FromBody] TeamInput input,
        CancellationToken cancellationToken)
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        var version = header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
        return Ok(await teams.UpdateAsync(teamId, version, input, cancellationToken));
    }
}
