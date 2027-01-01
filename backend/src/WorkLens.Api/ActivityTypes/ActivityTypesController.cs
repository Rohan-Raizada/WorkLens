using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.ActivityTypes;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.ActivityTypes;

/// <summary>Activity types (CFG-02). Anyone signed in may list them; changes need activitytypes.manage.</summary>
[ApiController]
[Route("api/v1/activity-types")]
[Authorize]
public sealed class ActivityTypesController(IActivityTypeService types) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await types.ListAsync(cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.ActivityTypesManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] ActivityTypeInput input,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await types.CreateAsync(input, cancellationToken));

    [HttpPut("{typeId:guid}")]
    [HasPermission(PermissionCatalog.ActivityTypesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid typeId,
        [FromBody] ActivityTypeInput input,
        CancellationToken cancellationToken) =>
        Ok(await types.UpdateAsync(typeId, RequiredVersion(), input, cancellationToken));

    [HttpPost("{typeId:guid}/activate")]
    [HasPermission(PermissionCatalog.ActivityTypesManage)]
    public async Task<IActionResult> ActivateAsync(Guid typeId, CancellationToken cancellationToken) =>
        Ok(await types.SetActiveAsync(typeId, RequiredVersion(), isActive: true, cancellationToken));

    [HttpPost("{typeId:guid}/deactivate")]
    [HasPermission(PermissionCatalog.ActivityTypesManage)]
    public async Task<IActionResult> DeactivateAsync(Guid typeId, CancellationToken cancellationToken) =>
        Ok(await types.SetActiveAsync(typeId, RequiredVersion(), isActive: false, cancellationToken));

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
