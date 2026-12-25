using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Offices;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Offices;

/// <summary>Offices (CFG-04). Anyone signed in may list them; changes need offices.manage.</summary>
[ApiController]
[Route("api/v1/offices")]
[Authorize]
public sealed class OfficesController(IOfficeService offices) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await offices.ListAsync(cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.OfficesManage)]
    public async Task<IActionResult> CreateAsync([FromBody] OfficeInput input, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await offices.CreateAsync(input, cancellationToken));

    [HttpPut("{officeId:guid}")]
    [HasPermission(PermissionCatalog.OfficesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid officeId,
        [FromBody] OfficeInput input,
        CancellationToken cancellationToken) =>
        Ok(await offices.UpdateAsync(officeId, RequiredVersion(), input, cancellationToken));

    [HttpPost("{officeId:guid}/deactivate")]
    [HasPermission(PermissionCatalog.OfficesManage)]
    public async Task<IActionResult> DeactivateAsync(Guid officeId, CancellationToken cancellationToken)
    {
        await offices.DeactivateAsync(officeId, RequiredVersion(), cancellationToken);
        return NoContent();
    }

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
