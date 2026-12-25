using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Roles;
using WorkLens.Domain.Common;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Roles;

/// <summary>Role editor endpoints (EMP-08). A change needs the version from the ETag in If-Match.</summary>
[ApiController]
[Route("api/v1/roles")]
public sealed class RolesController(IRoleService roles, ICurrentUserContext currentUser) : ControllerBase
{
    [HttpGet]
    [HasPermission(PermissionCatalog.RolesManage, PermissionCatalog.EmployeesManage)]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await roles.ListAsync(cancellationToken));

    [HttpGet("{roleId:guid}")]
    [HasPermission(PermissionCatalog.RolesManage)]
    public async Task<IActionResult> GetAsync(Guid roleId, CancellationToken cancellationToken) =>
        WithVersion(await roles.GetAsync(roleId, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.RolesManage)]
    public async Task<IActionResult> CreateAsync([FromBody] RoleInput input, CancellationToken cancellationToken)
    {
        var created = await roles.CreateAsync(CallerId(), input, cancellationToken);
        Response.Headers.ETag = Quote(created.Version);
        return Created($"/api/v1/roles/{created.Id}", created);
    }

    [HttpPut("{roleId:guid}")]
    [HasPermission(PermissionCatalog.RolesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid roleId,
        [FromBody] RoleInput input,
        CancellationToken cancellationToken) =>
        WithVersion(await roles.UpdateAsync(CallerId(), roleId, RequiredVersion(), input, cancellationToken));

    [HttpDelete("{roleId:guid}")]
    [HasPermission(PermissionCatalog.RolesManage)]
    public async Task<IActionResult> DeleteAsync(Guid roleId, CancellationToken cancellationToken)
    {
        await roles.DeleteAsync(roleId, RequiredVersion(), cancellationToken);
        return NoContent();
    }

    private static string Quote(string version) => $"\"{version}\"";

    private OkObjectResult WithVersion(RoleDetail role)
    {
        Response.Headers.ETag = Quote(role.Version);
        return Ok(role);
    }

    private Guid CallerId() => currentUser.UserId ?? throw new DomainException(ErrorCodes.Unauthorized);

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
