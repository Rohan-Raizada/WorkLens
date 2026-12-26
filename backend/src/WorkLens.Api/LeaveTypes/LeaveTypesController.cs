using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.LeaveTypes;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.LeaveTypes;

/// <summary>Leave types (CFG-05). Anyone signed in may list them; changes need leavetypes.manage.</summary>
[ApiController]
[Route("api/v1/leave-types")]
[Authorize]
public sealed class LeaveTypesController(ILeaveTypeService types) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await types.ListAsync(cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.LeaveTypesManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] LeaveTypeInput input,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await types.CreateAsync(input, cancellationToken));

    [HttpPut("{typeId:guid}")]
    [HasPermission(PermissionCatalog.LeaveTypesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid typeId,
        [FromBody] LeaveTypeInput input,
        CancellationToken cancellationToken) =>
        Ok(await types.UpdateAsync(typeId, RequiredVersion(), input, cancellationToken));

    [HttpPost("{typeId:guid}/activate")]
    [HasPermission(PermissionCatalog.LeaveTypesManage)]
    public async Task<IActionResult> ActivateAsync(Guid typeId, CancellationToken cancellationToken) =>
        Ok(await types.SetActiveAsync(typeId, RequiredVersion(), isActive: true, cancellationToken));

    [HttpPost("{typeId:guid}/deactivate")]
    [HasPermission(PermissionCatalog.LeaveTypesManage)]
    public async Task<IActionResult> DeactivateAsync(Guid typeId, CancellationToken cancellationToken) =>
        Ok(await types.SetActiveAsync(typeId, RequiredVersion(), isActive: false, cancellationToken));

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
