#pragma warning disable MA0048, SA1402 // Thin controllers of the time and overview modules are kept together.
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Work;
using WorkLens.Domain.Common;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Api.Work;

[ApiController]
[Route("api/v1/leave")]
public sealed class LeaveController(ILeaveService leave, ICurrentUserContext user, TimeProvider clock) : CallerController(user)
{
    [HttpGet, HasPermission(P.LeavesApply)]
    public async Task<IActionResult> MineAsync(CancellationToken cancellationToken) => Ok(await leave.ListAsync(CallerId, team: false, cancellationToken));

    [HttpGet("team"), HasPermission(P.LeavesApprove)]
    public async Task<IActionResult> TeamAsync(CancellationToken cancellationToken) => Ok(await leave.ListAsync(CallerId, team: true, cancellationToken));

    [HttpGet("policy"), HasPermission(P.LeavesApply)]
    public async Task<IActionResult> PolicyAsync(CancellationToken cancellationToken) => Ok(await leave.PolicyAsync(CallerId, cancellationToken));

    [HttpGet("balances"), HasPermission(P.LeavesApply)]
    public async Task<IActionResult> BalancesAsync([FromQuery] int? year, CancellationToken cancellationToken) => Ok(await leave.BalancesAsync(CallerId, year ?? clock.GetLocalNow().Year, cancellationToken));

    [HttpPost, HasPermission(P.LeavesApply)]
    public async Task<IActionResult> ApplyAsync([FromBody] LeaveInput input, CancellationToken cancellationToken)
    {
        await leave.ApplyAsync(CallerId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("{leaveId:guid}/decision"), HasPermission(P.LeavesApprove)]
    public async Task<IActionResult> DecideAsync(Guid leaveId, [FromBody] DecisionInput input, CancellationToken cancellationToken)
    {
        await leave.DecideAsync(CallerId, leaveId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("{leaveId:guid}/cancel"), HasPermission(P.LeavesApply)]
    public async Task<IActionResult> CancelAsync(Guid leaveId, CancellationToken cancellationToken)
    {
        await leave.CancelAsync(CallerId, leaveId, cancellationToken);
        return NoContent();
    }

    [HttpGet("compoff"), HasPermission(P.LeavesApply)]
    public async Task<IActionResult> CompOffsAsync(CancellationToken cancellationToken) => Ok(await leave.CompOffsAsync(CallerId, team: false, cancellationToken));

    [HttpGet("compoff/team"), HasPermission(P.LeavesApprove)]
    public async Task<IActionResult> TeamCompOffsAsync(CancellationToken cancellationToken) => Ok(await leave.CompOffsAsync(CallerId, team: true, cancellationToken));

    [HttpPost("compoff"), HasPermission(P.LeavesApply)]
    public async Task<IActionResult> RequestCompOffAsync([FromBody] CompOffInput input, CancellationToken cancellationToken)
    {
        await leave.RequestCompOffAsync(CallerId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("compoff/{creditId:guid}/decision"), HasPermission(P.LeavesApprove)]
    public async Task<IActionResult> DecideCompOffAsync(Guid creditId, [FromBody] DecisionInput input, CancellationToken cancellationToken)
    {
        await leave.DecideCompOffAsync(CallerId, creditId, input, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/timesheets")]
public sealed class TimesheetsController(ITimesheetService timesheets, ICurrentUserContext user, TimeProvider clock) : CallerController(user)
{
    [HttpGet, HasPermission(P.TimesheetsSubmit)]
    public async Task<IActionResult> WeekAsync([FromQuery] DateOnly? date, CancellationToken cancellationToken) =>
        Ok(await timesheets.WeekAsync(CallerId, date ?? DateOnly.FromDateTime(clock.GetLocalNow().DateTime), cancellationToken));

    [HttpGet("team"), HasPermission(P.TimesheetsApprove)]
    public async Task<IActionResult> QueueAsync(CancellationToken cancellationToken) => Ok(await timesheets.QueueAsync(CallerId, cancellationToken));

    [HttpPost("submit"), HasPermission(P.TimesheetsSubmit)]
    public async Task<IActionResult> SubmitAsync([FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        await timesheets.SubmitAsync(CallerId, date ?? DateOnly.FromDateTime(clock.GetLocalNow().DateTime), cancellationToken);
        return NoContent();
    }

    [HttpPost("{timesheetId:guid}/decision"), HasPermission(P.TimesheetsApprove)]
    public async Task<IActionResult> DecideAsync(Guid timesheetId, [FromBody] DecisionInput input, CancellationToken cancellationToken)
    {
        await timesheets.DecideAsync(CallerId, timesheetId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("{timesheetId:guid}/unlock"), HasPermission(P.TimesheetsUnlock)]
    public async Task<IActionResult> UnlockAsync(Guid timesheetId, [FromBody] TextInput input, CancellationToken cancellationToken)
    {
        await timesheets.UnlockAsync(CallerId, timesheetId, input, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/events")]
public sealed class EventsController(IEventService events, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet, HasPermission(P.EventsView)]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) => Ok(await events.ListAsync(CallerId, cancellationToken));

    [HttpPost, HasPermission(P.EventsManage)]
    public async Task<IActionResult> CreateAsync([FromBody] EventInput input, CancellationToken cancellationToken)
    {
        await events.SaveAsync(CallerId, null, input, cancellationToken);
        return NoContent();
    }

    [HttpPut("{eventId:guid}"), HasPermission(P.EventsManage)]
    public async Task<IActionResult> UpdateAsync(Guid eventId, [FromBody] EventInput input, CancellationToken cancellationToken)
    {
        await events.SaveAsync(CallerId, eventId, input, cancellationToken);
        return NoContent();
    }

    [HttpPost("{eventId:guid}/cancel"), HasPermission(P.EventsManage)]
    public async Task<IActionResult> CancelAsync(Guid eventId, CancellationToken cancellationToken)
    {
        await events.CancelAsync(CallerId, eventId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{eventId:guid}/register"), HasPermission(P.EventsRegister)]
    public async Task<IActionResult> RegisterAsync(Guid eventId, [FromQuery] bool? join, CancellationToken cancellationToken)
    {
        await events.RegisterAsync(CallerId, eventId, join != false, cancellationToken);
        return NoContent();
    }

    [HttpGet("{eventId:guid}/attendees"), HasPermission(P.EventsAttendanceMark)]
    public async Task<IActionResult> AttendeesAsync(Guid eventId, CancellationToken cancellationToken) => Ok(await events.AttendeesAsync(eventId, cancellationToken));

    [HttpPost("{eventId:guid}/attendees/{employeeId:guid}"), HasPermission(P.EventsAttendanceMark)]
    public async Task<IActionResult> AttendanceAsync(Guid eventId, Guid employeeId, [FromQuery] bool? attended, CancellationToken cancellationToken)
    {
        await events.MarkAttendanceAsync(CallerId, eventId, employeeId, attended == true, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/reports")]
public sealed class ReportsController(IReportService reports, ICurrentUserContext user, TimeProvider clock) : CallerController(user)
{
    [HttpGet("{kind}"), HasPermission(P.ReportsViewSelf)]
    public async Task<IActionResult> RunAsync(string kind, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken) =>
        Ok(await reports.RunAsync(CallerId, kind, from ?? MonthStart(), to ?? Today(), cancellationToken));

    [HttpGet("{kind}/csv"), HasPermission(P.ReportsExport)]
    public async Task<IActionResult> ExportAsync(string kind, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
    {
        var table = await reports.RunAsync(CallerId, kind, from ?? MonthStart(), to ?? Today(), cancellationToken);
        var csv = new StringBuilder();
        foreach (var row in table.Rows.Prepend(table.Columns))
        {
            csv.AppendJoin(',', row.Select(Cell)).Append("\r\n");
        }

        return File([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())], "text/csv", $"{kind}-report.csv");
    }

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private DateOnly MonthStart() => new(Today().Year, Today().Month, 1);

    /// <summary>Quotes every cell, and defuses text a spreadsheet would run as a formula.</summary>
    private static string Cell(string value)
    {
        var safe = value.Length > 0 && "=+-@\t\r".Contains(value[0], StringComparison.Ordinal) ? "'" + value : value;
        return "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}

[ApiController]
[Route("api/v1/overview")]
public sealed class OverviewController(IOverviewService overview, ICurrentUserContext user) : CallerController(user)
{
    [HttpGet("dashboard"), Authorize]
    public async Task<IActionResult> DashboardAsync(CancellationToken cancellationToken) => Ok(await overview.DashboardAsync(CallerId, cancellationToken));

    [HttpGet("work"), Authorize]
    public async Task<IActionResult> WorkProfileAsync(CancellationToken cancellationToken) => Ok(await overview.WorkProfileAsync(CallerId, cancellationToken));

    [HttpGet("audit"), HasPermission(P.AuditView)]
    public async Task<IActionResult> AuditAsync([FromQuery] int? page, [FromQuery] string? entity, CancellationToken cancellationToken) =>
        Ok(await overview.AuditAsync(page ?? 1, entity, cancellationToken));

    [HttpGet("setup"), HasPermission(P.SettingsManage)]
    public async Task<IActionResult> SetupAsync(CancellationToken cancellationToken) => Ok(await overview.SetupAsync(cancellationToken));

    [HttpGet("switches"), Authorize]
    public async Task<IActionResult> SwitchesAsync(CancellationToken cancellationToken) => Ok(await overview.SwitchesAsync(cancellationToken));

    [HttpPut("switches/{key}"), HasPermission(P.SettingsManage)]
    public async Task<IActionResult> SetSwitchAsync(string key, [FromBody] SwitchInput input, CancellationToken cancellationToken)
    {
        await overview.SetSwitchAsync(key, input.Enabled == true, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1")]
public sealed class UploadsController(IPhotoService photos, IImportService imports, ICurrentUserContext user) : CallerController(user)
{
    private const int MaxBytes = 2 * 1024 * 1024;

    [HttpGet("photos/{employeeId:guid}"), Authorize]
    public async Task<IActionResult> PhotoAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await photos.GetAsync(employeeId, cancellationToken) is { } image ? File(image, "image/webp") : NoContent();

    [HttpPut("photos/me"), HasPermission(P.ProfileEdit), RequestSizeLimit(MaxBytes + 4096)]
    public async Task<IActionResult> SavePhotoAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length > MaxBytes)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "photo", ["LENGTH"]);
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        await photos.SaveAsync(CallerId, buffer.ToArray(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("photos/me"), HasPermission(P.ProfileEdit)]
    public async Task<IActionResult> DeletePhotoAsync(CancellationToken cancellationToken)
    {
        await photos.DeleteAsync(CallerId, cancellationToken);
        return NoContent();
    }

    [HttpPost("employee-imports"), HasPermission(P.EmployeesManage), RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> ImportAsync([FromBody] TextInput input, CancellationToken cancellationToken) =>
        Ok(await imports.ImportEmployeesAsync(CallerId, input.Text ?? string.Empty, cancellationToken));
}
