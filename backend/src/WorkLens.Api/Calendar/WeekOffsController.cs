using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Calendar;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Calendar;

/// <summary>Weekly off days of an office (CFG-04).</summary>
[ApiController]
[Route("api/v1/offices/{officeId:guid}/week-offs")]
[Authorize]
public sealed class WeekOffsController(IWeekOffService weekOffs) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAsync(Guid officeId, CancellationToken cancellationToken) =>
        Ok(await weekOffs.GetAsync(officeId, cancellationToken));

    [HttpPut]
    [HasPermission(PermissionCatalog.OfficesManage)]
    public async Task<IActionResult> ChangeAsync(
        Guid officeId,
        [FromBody] WeekOffChange change,
        CancellationToken cancellationToken) =>
        Ok(await weekOffs.ChangeAsync(officeId, RequiredVersion(), change, cancellationToken));

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
