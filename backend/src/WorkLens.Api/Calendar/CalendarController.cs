using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Application.Calendar;

namespace WorkLens.Api.Calendar;

/// <summary>Resolved off-days of an office (CFG-04 rule 9).</summary>
[ApiController]
[Route("api/v1/calendar")]
[Authorize]
public sealed class CalendarController(IWeekOffService weekOffs) : ControllerBase
{
    [HttpGet("week-offs")]
    public async Task<IActionResult> WeekOffsAsync(
        [FromQuery] Guid officeId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken) =>
        Ok(await weekOffs.ResolveAsync(officeId, from, to, cancellationToken));
}
