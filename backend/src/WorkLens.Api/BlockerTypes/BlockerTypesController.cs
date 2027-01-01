using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.BlockerTypes;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.BlockerTypes;

/// <summary>Blocker types (CFG-06). Anyone signed in may list them; changes need blockertypes.manage.</summary>
[ApiController]
[Route("api/v1/blocker-types")]
[Authorize]
public sealed class BlockerTypesController(IBlockerTypeService types) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await types.ListAsync(cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.BlockerTypesManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] BlockerTypeInput input,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await types.CreateAsync(input, cancellationToken));

    [HttpPut("{typeId:guid}")]
    [HasPermission(PermissionCatalog.BlockerTypesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid typeId,
        [FromBody] BlockerTypeInput input,
        CancellationToken cancellationToken) =>
        Ok(await types.UpdateAsync(typeId, RequiredVersion(), input, cancellationToken));

    [HttpPost("{typeId:guid}/activate")]
    [HasPermission(PermissionCatalog.BlockerTypesManage)]
    public async Task<IActionResult> ActivateAsync(Guid typeId, CancellationToken cancellationToken) =>
        Ok(await types.SetActiveAsync(typeId, RequiredVersion(), isActive: true, cancellationToken));

    [HttpPost("{typeId:guid}/deactivate")]
    [HasPermission(PermissionCatalog.BlockerTypesManage)]
    public async Task<IActionResult> DeactivateAsync(Guid typeId, CancellationToken cancellationToken) =>
        Ok(await types.SetActiveAsync(typeId, RequiredVersion(), isActive: false, cancellationToken));

    [HttpPut("reorder")]
    [HasPermission(PermissionCatalog.BlockerTypesManage)]
    public async Task<IActionResult> ReorderAsync(
        [FromBody] IReadOnlyList<Guid> orderedIds,
        CancellationToken cancellationToken) =>
        Ok(await types.ReorderAsync(orderedIds, cancellationToken));

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
