#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Weekly timesheets, locked only once a manager approves (TMS).</summary>
public sealed class TimesheetService(WorkLensDbContext db, IEmployeeScope scope, WorkingDays days, TimeProvider clock) : ITimesheetService
{
    public async Task<TimesheetView> WeekAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var start = WeekStart(date);
        var sheet = await db.Set<Timesheet>().AsNoTracking().FirstOrDefaultAsync(entry => entry.EmployeeId == employeeId && entry.WeekStart == start, cancellationToken);
        var total = await TotalAsync(employeeId, start, cancellationToken);
        var expected = (await days.ExpectedAsync(employeeId, start, start.AddDays(6), cancellationToken)).Values.Sum();
        var name = await db.Employees.Where(employee => employee.Id == employeeId).Select(employee => employee.DisplayName).SingleAsync(cancellationToken);
        return new TimesheetView(sheet?.Id, employeeId, name, start, sheet?.Status ?? "DRAFT", total, expected, sheet?.Comment);
    }

    public async Task<IReadOnlyList<TimesheetView>> QueueAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var team = await TeamAsync(callerId, cancellationToken);
        var sheets = await db.Set<Timesheet>().AsNoTracking()
            .Where(entry => team.Contains(entry.EmployeeId) && (entry.Status == "SUBMITTED" || entry.Status == "APPROVED"))
            .OrderByDescending(entry => entry.WeekStart).Take(200).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        return [.. sheets.Select(entry => new TimesheetView(entry.Id, entry.EmployeeId, names.GetValueOrDefault(entry.EmployeeId, string.Empty), entry.WeekStart, entry.Status, entry.TotalMinutes, 0, entry.Comment))];
    }

    public async Task SubmitAsync(Guid callerId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var start = WeekStart(date);
        if (!await WorkTracking.AppliesAsync(db, callerId, cancellationToken))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "week", ["NOT_TRACKED"]);
        }

        var total = await TotalAsync(callerId, start, cancellationToken);
        // A week with nothing expected, such as one spent on leave, is submitted empty.
        if (start > WorkRules.Today(clock)
            || (total == 0 && (await days.ExpectedAsync(callerId, start, start.AddDays(6), cancellationToken)).Values.Sum() > 0))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "week", ["NOTHING_LOGGED"]);
        }

        var sheet = await db.Set<Timesheet>().FirstOrDefaultAsync(entry => entry.EmployeeId == callerId && entry.WeekStart == start, cancellationToken);
        if (sheet is null)
        {
            sheet = new Timesheet { EmployeeId = callerId, WeekStart = start, Status = "DRAFT" };
            db.Set<Timesheet>().Add(sheet);
        }

        if (sheet.Status is "SUBMITTED" or "APPROVED")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        sheet.Status = "SUBMITTED";
        sheet.TotalMinutes = total;
        var manager = await db.EmployeeManagerAssignments.Where(line => line.EmployeeId == callerId && line.EffectiveTo == null).Select(line => (Guid?)line.ManagerId).FirstOrDefaultAsync(cancellationToken);
        WorkRules.Notify(db, manager, callerId, "A timesheet needs your approval", "/timesheets");
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DecideAsync(Guid callerId, Guid timesheetId, DecisionInput input, CancellationToken cancellationToken = default)
    {
        var sheet = await TeamSheetAsync(callerId, timesheetId, "SUBMITTED", cancellationToken);
        var approve = WorkRules.Required(input.Approve, "approve");
        sheet.Status = approve ? "APPROVED" : "REJECTED";
        sheet.Comment = approve ? WorkRules.Optional(input.Comment, "comment", 500) : WorkRules.Text(input.Comment, "comment", 500);
        sheet.DecidedById = callerId;
        sheet.TotalMinutes = await TotalAsync(sheet.EmployeeId, sheet.WeekStart, cancellationToken);
        WorkRules.Notify(db, sheet.EmployeeId, callerId, $"Your timesheet for week of {sheet.WeekStart:dd MMM} was {sheet.Status}", "/timesheets");
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UnlockAsync(Guid callerId, Guid timesheetId, TextInput input, CancellationToken cancellationToken = default)
    {
        var sheet = await TeamSheetAsync(callerId, timesheetId, "APPROVED", cancellationToken);
        sheet.Status = "DRAFT";
        sheet.Comment = WorkRules.Text(input.Text, "text", 500);
        WorkRules.Notify(db, sheet.EmployeeId, callerId, $"Your timesheet for week of {sheet.WeekStart:dd MMM} was unlocked", "/timesheets");
        await db.SaveChangesAsync(cancellationToken);
    }

    private static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private async Task<Timesheet> TeamSheetAsync(Guid callerId, Guid timesheetId, string status, CancellationToken cancellationToken)
    {
        var team = await TeamAsync(callerId, cancellationToken);
        var sheet = await db.Set<Timesheet>().SingleOrDefaultAsync(entry => entry.Id == timesheetId && team.Contains(entry.EmployeeId), cancellationToken) ?? throw WorkRules.NotFound();
        return sheet.Status == status ? sheet : throw new DomainException(ErrorCodes.InvalidState);
    }

    private async Task<List<Guid>> TeamAsync(Guid callerId, CancellationToken cancellationToken) =>
        [.. await scope.ApprovableIdsAsync(callerId, cancellationToken)];

    private async Task<int> TotalAsync(Guid employeeId, DateOnly start, CancellationToken cancellationToken)
    {
        var end = start.AddDays(6);
        return await db.Set<WorkLog>().Where(log => log.EmployeeId == employeeId && log.WorkDate >= start && log.WorkDate <= end).SumAsync(log => log.Minutes, cancellationToken);
    }
}
