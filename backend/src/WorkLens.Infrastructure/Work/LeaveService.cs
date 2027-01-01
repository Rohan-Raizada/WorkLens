#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Leave requests, balances and comp-off (LVE).</summary>
public sealed class LeaveService(WorkLensDbContext db, IEmployeeScope scope, WorkingDays days, AccountAccess writes, TimeProvider clock) : ILeaveService
{
    public async Task<IReadOnlyList<LeaveView>> ListAsync(Guid callerId, bool team, CancellationToken cancellationToken = default)
    {
        var ids = team ? await TeamAsync(callerId, cancellationToken) : [callerId];
        var requests = await db.Set<LeaveRequest>().AsNoTracking().Where(entry => ids.Contains(entry.EmployeeId))
            .OrderByDescending(entry => entry.FromDate).Take(500).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        var types = await db.LeaveTypes.AsNoTracking().ToDictionaryAsync(type => type.Id, type => type.Name, cancellationToken);
        return
        [
            .. requests.Select(entry => new LeaveView(entry.Id, entry.EmployeeId, names.GetValueOrDefault(entry.EmployeeId, string.Empty), types.GetValueOrDefault(entry.LeaveTypeId, string.Empty),
                entry.FromDate, entry.ToDate, entry.HalfDay, entry.Days, entry.Reason, entry.Status, entry.Comment)),
        ];
    }

    public async Task<LeavePolicy> PolicyAsync(Guid callerId, CancellationToken cancellationToken = default) =>
        new(await LeaveCounting.IsCountedAsync(db, callerId, cancellationToken));

    public async Task<IReadOnlyList<LeaveBalance>> BalancesAsync(Guid employeeId, int year, CancellationToken cancellationToken = default)
    {
        if (!await LeaveCounting.IsCountedAsync(db, employeeId, cancellationToken))
        {
            return [];
        }

        var types = await db.LeaveTypes.AsNoTracking().Where(type => type.IsActive && type.DeductsFromBalance).OrderBy(type => type.Name).ToListAsync(cancellationToken);
        var entitlements = await db.LeaveTypeEntitlements.AsNoTracking().Where(entry => entry.FromYear <= year).ToListAsync(cancellationToken);
        var first = new DateOnly(year, 1, 1);
        var last = new DateOnly(year, 12, 31);
        var taken = await db.Set<LeaveRequest>().AsNoTracking()
            .Where(entry => entry.EmployeeId == employeeId && entry.FromDate >= first && entry.FromDate <= last && (entry.Status == "PENDING" || entry.Status == "APPROVED"))
            .ToListAsync(cancellationToken);
        var credits = await db.Set<CompOffCredit>().Where(entry => entry.EmployeeId == employeeId && entry.Status == "APPROVED").SumAsync(entry => entry.Days, cancellationToken);
        return
        [
            .. types.Select(type =>
            {
                var allowed = type.Behavior == LeaveBehavior.CompOff
                    ? credits
                    : entitlements.Where(entry => entry.LeaveTypeId == type.Id).OrderByDescending(entry => entry.FromYear).Select(entry => entry.Days).FirstOrDefault();
                var used = taken.Where(entry => entry.LeaveTypeId == type.Id).Sum(entry => entry.Days);
                return new LeaveBalance(type.Id, type.Name, allowed, used, allowed - used);
            }),
        ];
    }

    public async Task ApplyAsync(Guid callerId, LeaveInput input, CancellationToken cancellationToken = default)
    {
        var typeId = WorkRules.Required(input.LeaveTypeId, "leaveTypeId");
        var from = WorkRules.Required(input.FromDate, "fromDate");
        var to = WorkRules.Required(input.ToDate, "toDate");
        var half = input.HalfDay == true;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await writes.LockWritesAsync(cancellationToken);
        var type = await db.LeaveTypes.SingleOrDefaultAsync(entry => entry.Id == typeId && entry.IsActive, cancellationToken) ?? throw WorkRules.NotFound();
        if (to < from || to.DayNumber - from.DayNumber > 180 || (half && (from != to || !type.AllowHalfDay)))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "toDate", ["RANGE"]);
        }

        var count = await CountAsync(callerId, from, to, half, cancellationToken);
        await EnsureNoOverlapAsync(callerId, from, to, cancellationToken);
        var counted = await LeaveCounting.IsCountedAsync(db, callerId, cancellationToken);
        if (!counted && type.Behavior == LeaveBehavior.CompOff)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "leaveTypeId", ["NOT_ELIGIBLE"]);
        }

        if (counted && type.DeductsFromBalance && !type.AllowNegativeBalance)
        {
            var balance = (await BalancesAsync(callerId, from.Year, cancellationToken)).FirstOrDefault(entry => entry.LeaveTypeId == typeId);
            if (balance is null || balance.Available < count)
            {
                throw new DomainException(ErrorCodes.LeaveBalanceTooLow);
            }
        }

        if (type.ReasonRequiredAfterDays is { } limit && count > limit)
        {
            WorkRules.Text(input.Reason, "reason", 500);
        }

        var request = new LeaveRequest
        {
            EmployeeId = callerId,
            LeaveTypeId = typeId,
            FromDate = from,
            ToDate = to,
            HalfDay = half,
            Days = count,
            Reason = WorkRules.Optional(input.Reason, "reason", 500),
            Status = type.RequiresApproval ? "PENDING" : "APPROVED",
        };
        if (type.Behavior != LeaveBehavior.Informational)
        {
            // Leave that needs no approval takes effect now, so it meets the approval rules now.
            await EnsureWeekOpenAsync(callerId, from, to, submittedLocks: !type.RequiresApproval, cancellationToken);
            if (!type.RequiresApproval)
            {
                await EnsureNothingLoggedAsync(request, cancellationToken);
            }
        }

        db.Set<LeaveRequest>().Add(request);
        await NotifyManagerAsync(callerId, "A leave request needs your decision", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DecideAsync(Guid callerId, Guid leaveId, DecisionInput input, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await writes.LockWritesAsync(cancellationToken);
        var request = await db.Set<LeaveRequest>().SingleOrDefaultAsync(entry => entry.Id == leaveId, cancellationToken) ?? throw WorkRules.NotFound();
        await EnsureCanDecideAsync(callerId, request.EmployeeId, request.Status, cancellationToken);
        var approve = WorkRules.Required(input.Approve, "approve");
        if (approve && !await db.LeaveTypes.AnyAsync(type => type.Id == request.LeaveTypeId && type.Behavior == LeaveBehavior.Informational, cancellationToken))
        {
            await EnsureWeekOpenAsync(request.EmployeeId, request.FromDate, request.ToDate, submittedLocks: true, cancellationToken);
            await EnsureNothingLoggedAsync(request, cancellationToken);
        }

        request.Status = approve ? "APPROVED" : "REJECTED";
        request.Comment = approve ? WorkRules.Optional(input.Comment, "comment", 500) : WorkRules.Text(input.Comment, "comment", 500);
        request.DecidedById = callerId;
        WorkRules.Notify(db, request.EmployeeId, callerId, $"Your leave from {request.FromDate:dd MMM} was {(approve ? "approved" : "rejected")}", "/leave");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid callerId, Guid leaveId, CancellationToken cancellationToken = default)
    {
        var request = await db.Set<LeaveRequest>().SingleOrDefaultAsync(entry => entry.Id == leaveId && entry.EmployeeId == callerId, cancellationToken) ?? throw WorkRules.NotFound();
        var started = request.Status == "APPROVED" && request.FromDate <= WorkRules.Today(clock);
        if (request.Status is not ("PENDING" or "APPROVED") || started)
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        request.Status = "CANCELLED";
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CompOffView>> CompOffsAsync(Guid callerId, bool team, CancellationToken cancellationToken = default)
    {
        var ids = team ? await TeamAsync(callerId, cancellationToken) : [callerId];
        var credits = await db.Set<CompOffCredit>().AsNoTracking().Where(entry => ids.Contains(entry.EmployeeId))
            .OrderByDescending(entry => entry.WorkedDate).Take(500).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        return [.. credits.Select(entry => new CompOffView(entry.Id, names.GetValueOrDefault(entry.EmployeeId, string.Empty), entry.WorkedDate, entry.Days, entry.Reason, entry.Status))];
    }

    public async Task RequestCompOffAsync(Guid callerId, CompOffInput input, CancellationToken cancellationToken = default)
    {
        var worked = WorkRules.Required(input.WorkedDate, "workedDate");
        var amount = input.Days is 0.5m or 1m ? input.Days.Value : throw DomainException.ForField(ErrorCodes.ValidationFailed, "days", ["RANGE"]);
        if (!await LeaveCounting.IsCountedAsync(db, callerId, cancellationToken))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "workedDate", ["NOT_ELIGIBLE"]);
        }

        var person = await db.Employees.AsNoTracking().SingleAsync(employee => employee.Id == callerId, cancellationToken);
        var off = await days.OffDatesAsync(person.OfficeId, worked, worked, cancellationToken);
        var taken = await db.Set<CompOffCredit>().AnyAsync(entry => entry.EmployeeId == callerId && entry.WorkedDate == worked && entry.Status != "REJECTED", cancellationToken);
        if (worked > WorkRules.Today(clock) || !off.Contains(worked) || taken)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "workedDate", ["NOT_AN_OFF_DAY"]);
        }

        db.Set<CompOffCredit>().Add(new CompOffCredit { EmployeeId = callerId, WorkedDate = worked, Days = amount, Reason = WorkRules.Text(input.Reason, "reason", 500), Status = "PENDING" });
        await NotifyManagerAsync(callerId, "A comp-off request needs your decision", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DecideCompOffAsync(Guid callerId, Guid creditId, DecisionInput input, CancellationToken cancellationToken = default)
    {
        var credit = await db.Set<CompOffCredit>().SingleOrDefaultAsync(entry => entry.Id == creditId, cancellationToken) ?? throw WorkRules.NotFound();
        await EnsureCanDecideAsync(callerId, credit.EmployeeId, credit.Status, cancellationToken);
        credit.Status = WorkRules.Required(input.Approve, "approve") ? "APPROVED" : "REJECTED";
        credit.DecidedById = callerId;
        WorkRules.Notify(db, credit.EmployeeId, callerId, $"Your comp-off for {credit.WorkedDate:dd MMM} was {credit.Status}", "/leave");
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<decimal> CountAsync(Guid employeeId, DateOnly from, DateOnly to, bool half, CancellationToken cancellationToken)
    {
        var officeId = await db.Employees.Where(employee => employee.Id == employeeId).Select(employee => employee.OfficeId).SingleAsync(cancellationToken);
        var off = await days.OffDatesAsync(officeId, from, to, cancellationToken);
        var working = to.DayNumber - from.DayNumber + 1 - off.Count;
        if (working <= 0)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "fromDate", ["NO_WORKING_DAY"]);
        }

        return half ? 0.5m : working;
    }

    private async Task EnsureNoOverlapAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        if (await db.Set<LeaveRequest>().AnyAsync(entry => entry.EmployeeId == employeeId && (entry.Status == "PENDING" || entry.Status == "APPROVED") && entry.FromDate <= to && entry.ToDate >= from, cancellationToken))
        {
            throw new DomainException(ErrorCodes.LeaveOverlap);
        }
    }

    private async Task EnsureWeekOpenAsync(Guid employeeId, DateOnly from, DateOnly to, bool submittedLocks, CancellationToken cancellationToken)
    {
        var first = from.AddDays(-6);
        if (await db.Set<Timesheet>().AnyAsync(sheet => sheet.EmployeeId == employeeId && sheet.WeekStart >= first && sheet.WeekStart <= to && (sheet.Status == "APPROVED" || (submittedLocks && sheet.Status == "SUBMITTED")), cancellationToken))
        {
            throw new DomainException(ErrorCodes.LeavePeriodLocked);
        }
    }

    /// <summary>A full day of leave cannot cover logged time; half a day can.</summary>
    private async Task EnsureNothingLoggedAsync(LeaveRequest request, CancellationToken cancellationToken)
    {
        if (request.HalfDay)
        {
            return;
        }

        var logged = await db.Set<WorkLog>().Where(log => log.EmployeeId == request.EmployeeId && log.WorkDate >= request.FromDate && log.WorkDate <= request.ToDate)
            .Select(log => log.WorkDate).Distinct().ToListAsync(cancellationToken);
        var office = await db.Employees.Where(employee => employee.Id == request.EmployeeId).Select(employee => employee.OfficeId).SingleAsync(cancellationToken);
        var off = await days.OffDatesAsync(office, request.FromDate, request.ToDate, cancellationToken);
        var clashes = logged.Where(date => !off.Contains(date)).Order().Select(date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).ToArray();
        if (clashes.Length > 0)
        {
            throw DomainException.ForField(ErrorCodes.LeaveConflictsWithWorklogs, "fromDate", clashes);
        }
    }

    private async Task<List<Guid>> TeamAsync(Guid callerId, CancellationToken cancellationToken) =>
        [.. await scope.ApprovableIdsAsync(callerId, cancellationToken)];

    private async Task EnsureCanDecideAsync(Guid callerId, Guid employeeId, string status, CancellationToken cancellationToken)
    {
        if (!(await TeamAsync(callerId, cancellationToken)).Contains(employeeId))
        {
            throw WorkRules.NotFound();
        }

        if (status != "PENDING")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }
    }

    private async Task NotifyManagerAsync(Guid employeeId, string title, CancellationToken cancellationToken)
    {
        var manager = await db.EmployeeManagerAssignments.Where(line => line.EmployeeId == employeeId && line.EffectiveTo == null).Select(line => (Guid?)line.ManagerId).FirstOrDefaultAsync(cancellationToken);
        WorkRules.Notify(db, manager, employeeId, title, "/leave");
    }
}
