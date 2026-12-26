#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Correction requests; approving one unlocks the week.</summary>
public sealed class CorrectionService(WorkLensDbContext db, IEmployeeScope scope, ITimesheetService timesheets) : ICorrectionService
{
    private const string Link = "/timesheets";

    public async Task<IReadOnlyList<CorrectionView>> ListAsync(Guid callerId, bool team, CancellationToken cancellationToken = default)
    {
        var people = team ? await TeamAsync(callerId, cancellationToken) : [callerId];
        var rows = await db.Set<TimesheetCorrection>().AsNoTracking().Where(entry => people.Contains(entry.RequestedById))
            .OrderByDescending(entry => entry.CreatedUtc).Take(100).ToListAsync(cancellationToken);
        var sheetIds = rows.Select(entry => entry.TimesheetId).ToList();
        var weeks = await db.Set<Timesheet>().Where(sheet => sheetIds.Contains(sheet.Id)).ToDictionaryAsync(sheet => sheet.Id, sheet => sheet.WeekStart, cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        return
        [
            .. rows.Select(entry => new CorrectionView(entry.Id, names.GetValueOrDefault(entry.RequestedById, string.Empty),
                weeks.GetValueOrDefault(entry.TimesheetId), entry.Reason, entry.Changes, entry.Status, entry.Comment)),
        ];
    }

    public async Task RequestAsync(Guid callerId, Guid timesheetId, CorrectionInput input, CancellationToken cancellationToken = default)
    {
        var reason = WorkRules.Text(input.Reason, "reason", 500, 10);
        var changes = WorkRules.Text(input.Changes, "changes", 1000, 10);
        var sheet = await db.Set<Timesheet>().SingleOrDefaultAsync(entry => entry.Id == timesheetId && entry.EmployeeId == callerId, cancellationToken) ?? throw WorkRules.NotFound();
        if (sheet.Status != "APPROVED"
            || await db.Set<TimesheetCorrection>().AnyAsync(entry => entry.TimesheetId == timesheetId && entry.Status == "PENDING", cancellationToken))
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        db.Set<TimesheetCorrection>().Add(new TimesheetCorrection { TimesheetId = timesheetId, RequestedById = callerId, Reason = reason, Changes = changes, Status = "PENDING" });
        var manager = await db.EmployeeManagerAssignments.Where(line => line.EmployeeId == callerId && line.EffectiveTo == null)
            .Select(line => (Guid?)line.ManagerId).FirstOrDefaultAsync(cancellationToken);
        WorkRules.Notify(db, manager, callerId, "A timesheet correction was requested", Link);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DecideAsync(Guid callerId, Guid correctionId, DecisionInput input, CancellationToken cancellationToken = default)
    {
        var approve = WorkRules.Required(input.Approve, "approve");
        var team = await TeamAsync(callerId, cancellationToken);
        var request = await db.Set<TimesheetCorrection>().SingleOrDefaultAsync(entry => entry.Id == correctionId && team.Contains(entry.RequestedById), cancellationToken)
            ?? throw WorkRules.NotFound();
        if (request.Status != "PENDING")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        request.Status = approve ? "APPROVED" : "REJECTED";
        request.Comment = approve ? input.Comment?.Trim() : WorkRules.Text(input.Comment, "comment", 500);
        request.DecidedById = callerId;
        var sheet = await db.Set<Timesheet>().SingleAsync(entry => entry.Id == request.TimesheetId, cancellationToken);

        // The manager may already have unlocked the week by hand; approving then only closes the request.
        if (approve && sheet.Status == "APPROVED")
        {
            await timesheets.UnlockAsync(callerId, sheet.Id, new TextInput(request.Reason), cancellationToken);
        }
        else
        {
            WorkRules.Notify(db, request.RequestedById, callerId, $"Your correction request was {request.Status}", Link);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<List<Guid>> TeamAsync(Guid callerId, CancellationToken cancellationToken)
    {
        var visible = await scope.VisibleIdsAsync(callerId, cancellationToken)
            ?? await db.Employees.Select(employee => employee.Id).ToListAsync(cancellationToken);
        return [.. visible.Where(id => id != callerId)];
    }
}
