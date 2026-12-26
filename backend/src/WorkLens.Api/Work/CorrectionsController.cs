using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Work;
using WorkLens.Domain.Common;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Api.Work;

[ApiController]
[Route("api/v1/corrections")]
public sealed class CorrectionsController(ICorrectionService corrections, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet, HasPermission(P.TimesheetsSubmit)]
    public async Task<IActionResult> MineAsync(CancellationToken cancellationToken) => Ok(await corrections.ListAsync(CallerId, false, cancellationToken));

    [HttpGet("team"), HasPermission(P.TimesheetsUnlock)]
    public async Task<IActionResult> TeamAsync(CancellationToken cancellationToken) => Ok(await corrections.ListAsync(CallerId, true, cancellationToken));

    [HttpPost("{timesheetId:guid}"), HasPermission(P.TimesheetsSubmit)]
    public async Task<IActionResult> RequestAsync(Guid timesheetId, [FromBody] CorrectionInput input, CancellationToken cancellationToken)
    {
        await corrections.RequestAsync(CallerId, timesheetId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("{correctionId:guid}/decision"), HasPermission(P.TimesheetsUnlock)]
    public async Task<IActionResult> DecideAsync(Guid correctionId, [FromBody] DecisionInput input, CancellationToken cancellationToken)
    {
        await corrections.DecideAsync(CallerId, correctionId, input, cancellationToken);
        return NoContent();
    }
}
