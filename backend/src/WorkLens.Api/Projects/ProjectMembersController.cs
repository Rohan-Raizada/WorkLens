using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Projects;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Projects;

/// <summary>Project members and ownership (PRJ-03).</summary>
[ApiController]
[Route("api/v1/projects")]
public sealed class ProjectMembersController(
    IProjectMemberService members,
    ICurrentUserContext currentUser) : ControllerBase
{
    [HttpGet("people")]
    [HasPermission(PermissionCatalog.ProjectsMembersManage)]
    public async Task<IActionResult> PeopleAsync(CancellationToken cancellationToken) =>
        Ok(await members.PeopleAsync(cancellationToken));

    [HttpGet("{projectId:guid}/members")]
    [HasPermission(PermissionCatalog.ProjectsView)]
    public async Task<IActionResult> ListAsync(Guid projectId, CancellationToken cancellationToken) =>
        Ok(await members.ListAsync(CallerId(), projectId, cancellationToken));

    [HttpPost("{projectId:guid}/members")]
    [HasPermission(PermissionCatalog.ProjectsMembersManage)]
    public async Task<IActionResult> AddAsync(
        Guid projectId,
        [FromBody] ProjectMembersInput input,
        CancellationToken cancellationToken)
    {
        await members.AddAsync(CallerId(), projectId, input.EmployeeIds ?? [], cancellationToken);
        return NoContent();
    }

    [HttpDelete("{projectId:guid}/members/{employeeId:guid}")]
    [HasPermission(PermissionCatalog.ProjectsMembersManage)]
    public async Task<IActionResult> RemoveAsync(
        Guid projectId,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        await members.RemoveAsync(CallerId(), projectId, employeeId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{projectId:guid}/owner")]
    [HasPermission(PermissionCatalog.ProjectsMembersManage)]
    public async Task<IActionResult> TransferAsync(
        Guid projectId,
        [FromBody] ProjectOwnerInput input,
        CancellationToken cancellationToken)
    {
        await members.TransferAsync(CallerId(), projectId, input.OwnerId ?? Guid.Empty, cancellationToken);
        return NoContent();
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);
}
