using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Calendar;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Calendar;

/// <summary>Holidays (LVE-01). Anyone signed in may read them; changes need holidays.manage.</summary>
[ApiController]
[Route("api/v1/holidays")]
[Authorize]
public sealed class HolidaysController(IHolidayService holidays) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(
        [FromQuery] Guid officeId,
        [FromQuery] int year,
        CancellationToken cancellationToken) =>
        Ok(await holidays.ListAsync(officeId, year, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.HolidaysManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] HolidayInput input,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await holidays.CreateAsync(input, cancellationToken));

    [HttpPost("copy")]
    [HasPermission(PermissionCatalog.HolidaysManage)]
    public async Task<IActionResult> CopyAsync([FromBody] HolidayCopy copy, CancellationToken cancellationToken) =>
        Ok(await holidays.CopyAsync(copy, cancellationToken));

    [HttpPut("{holidayId:guid}")]
    [HasPermission(PermissionCatalog.HolidaysManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid holidayId,
        [FromBody] HolidayInput input,
        CancellationToken cancellationToken) =>
        Ok(await holidays.UpdateAsync(holidayId, RequiredVersion(), input, cancellationToken));

    [HttpDelete("{holidayId:guid}")]
    [HasPermission(PermissionCatalog.HolidaysManage)]
    public async Task<IActionResult> DeleteAsync(Guid holidayId, CancellationToken cancellationToken)
    {
        await holidays.DeleteAsync(holidayId, RequiredVersion(), cancellationToken);
        return NoContent();
    }

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
