using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Settings;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Limits every work log obeys, whether typed by a person or made by an event (LOG, EVT-05).</summary>
public sealed class WorkLogRules(WorkLensDbContext db, ISettingsService settings, TimeProvider clock)
{
    public async Task<(int LimitMinutes, int WarningMinutes, DateOnly EditableFrom)> CurrentAsync(CancellationToken cancellationToken)
    {
        var values = await settings.ValuesAsync(cancellationToken);
        int Minutes(string key) => (int)(decimal.Parse(values[key], CultureInfo.InvariantCulture) * 60);
        var window = int.Parse(values[SettingKeys.EditWindowDays], CultureInfo.InvariantCulture);
        return (Minutes(SettingKeys.DailyHourLimit), Minutes(SettingKeys.DailyHourWarning), WorkRules.Today(clock).AddDays(-window));
    }

    /// <summary>Refuses a week whose timesheet is approved.</summary>
    public async Task EnsureUnlockedAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken)
    {
        if (string.Equals(await WeekStatusAsync(employeeId, date, cancellationToken), "APPROVED", StringComparison.Ordinal))
        {
            throw new DomainException(ErrorCodes.TimesheetLocked);
        }
    }

    /// <summary>What a person may change by hand: not the future, not an approved week, not older than the window.</summary>
    public async Task EnsureEditableAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken)
    {
        if (date > WorkRules.Today(clock))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "workDate", ["FUTURE"]);
        }

        await EnsureUnlockedAsync(employeeId, date, cancellationToken);

        // A returned or unlocked week stays editable however old it is.
        if (date < (await CurrentAsync(cancellationToken)).EditableFrom
            && await WeekStatusAsync(employeeId, date, cancellationToken) is not ("REJECTED" or "DRAFT"))
        {
            throw new DomainException(ErrorCodes.WorklogEditWindow);
        }
    }

    public async Task EnsureFitsAsync(Guid employeeId, Guid? logId, DateOnly date, int minutes, CancellationToken cancellationToken)
    {
        if (minutes < 1)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "minutes", ["RANGE"]);
        }

        var others = await db.Set<WorkLog>().Where(log => log.EmployeeId == employeeId && log.WorkDate == date && log.Id != logId).SumAsync(log => log.Minutes, cancellationToken);
        if (others + minutes > (await CurrentAsync(cancellationToken)).LimitMinutes)
        {
            throw new DomainException(ErrorCodes.WorklogDailyLimit);
        }
    }

    private async Task<string?> WeekStatusAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken)
    {
        var first = date.AddDays(-6);
        return await db.Set<Timesheet>().Where(sheet => sheet.EmployeeId == employeeId && sheet.WeekStart >= first && sheet.WeekStart <= date)
            .Select(sheet => sheet.Status).FirstOrDefaultAsync(cancellationToken);
    }
}
