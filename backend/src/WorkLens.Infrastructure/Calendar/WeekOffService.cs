using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Calendar;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Calendar;

/// <summary>Reads and adds the week-off sets of an office.</summary>
public sealed class WeekOffService(
    WorkLensDbContext dbContext,
    AccountAccess access,
    TimeProvider timeProvider) : IWeekOffService
{
    private const int MaxOccurrence = 5;

    public async Task<WeekOffSchedule> GetAsync(Guid officeId, CancellationToken cancellationToken = default)
    {
        var office = await OfficeAsync(officeId, cancellationToken);
        var rows = await dbContext.OfficeWeekOffs.AsNoTracking()
            .Where(row => row.OfficeId == officeId)
            .ToListAsync(cancellationToken);
        var sets = rows.GroupBy(row => row.EffectiveFrom)
            .OrderBy(set => set.Key)
            .Select(set => new WeekOffSet(set.Key, [.. set.OrderBy(row => row.Day).Select(ToRule)]));
        return new WeekOffSchedule([.. sets], Convert.ToBase64String(office.RowVersion));
    }

    public async Task<IReadOnlyList<CalendarDay>> ResolveAsync(
        Guid officeId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        WeekOffRules.EnsureRange(from, to);
        var sets = (await GetAsync(officeId, cancellationToken)).Sets;
        return
        [
            .. Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
                .Select(from.AddDays)
                .Select(date => new CalendarDay(date, WeekOffRules.IsWeekOff(
                    sets.LastOrDefault(set => set.EffectiveFrom <= date)?.Rules ?? WeekOffRules.Default,
                    date))),
        ];
    }

    public async Task<WeekOffSchedule> ChangeAsync(
        Guid officeId,
        string version,
        WeekOffChange change,
        CancellationToken cancellationToken = default)
    {
        var rules = WeekOffRules.Validate(change.Rules);
        var from = change.EffectiveFrom
            ?? throw DomainException.ForField(ErrorCodes.ValidationFailed, "effectiveFrom", [HolidayRules.FormatCode]);
        WeekOffRules.EnsureNotPast(from, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var office = await OfficeAsync(officeId, cancellationToken);
        var current = Convert.ToBase64String(office.RowVersion);
        if (!string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }

        await ReplaceAsync(officeId, from, rules, cancellationToken);
        // The office carries the version of its calendar.
        dbContext.Entry(office).State = EntityState.Modified;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(officeId, cancellationToken);
    }

    private static WeekOffRule ToRule(OfficeWeekOff row) => new(
        row.Day.ToString(),
        [.. Enumerable.Range(1, MaxOccurrence).Where(value => (row.Occurrences & (1 << (value - 1))) != 0)]);

    private async Task ReplaceAsync(
        Guid officeId,
        DateOnly from,
        IReadOnlyList<WeekOffRule> rules,
        CancellationToken cancellationToken)
    {
        var same = await dbContext.OfficeWeekOffs
            .Where(row => row.OfficeId == officeId && row.EffectiveFrom == from)
            .ToListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        same.ForEach(row => row.MarkDeleted(null, now));
        dbContext.OfficeWeekOffs.AddRange(rules.Select(rule => new OfficeWeekOff
        {
            OfficeId = officeId,
            EffectiveFrom = from,
            Day = Enum.Parse<DayOfWeek>(rule.Day!),
            Occurrences = rule.Occurrences!.Sum(value => 1 << (value - 1)),
        }));
    }

    private async Task<Office> OfficeAsync(Guid officeId, CancellationToken cancellationToken) =>
        await dbContext.Offices.SingleOrDefaultAsync(office => office.Id == officeId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);
}
