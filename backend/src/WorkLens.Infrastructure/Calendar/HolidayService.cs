using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Calendar;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Calendar;

/// <summary>Reads and changes holidays, one write at a time inside a transaction.</summary>
public sealed class HolidayService(
    WorkLensDbContext dbContext,
    AccountAccess access,
    TimeProvider timeProvider) : IHolidayService
{
    private const int EditableDaysBack = 365;

    public async Task<IReadOnlyList<HolidaySummary>> ListAsync(
        Guid officeId,
        int year,
        CancellationToken cancellationToken = default)
    {
        HolidayRules.EnsureYear(year);
        var holidays = await InYear(officeId, year).AsNoTracking()
            .OrderBy(holiday => holiday.Date)
            .ToListAsync(cancellationToken);
        return [.. holidays.Select(ToSummary)];
    }

    public async Task<HolidaySummary> CreateAsync(
        HolidayInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = HolidayRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var officeId = await ActiveOfficeAsync(valid.OfficeId, cancellationToken);
        await EnsureDateFreeAsync(officeId, valid.Date!.Value, ownId: null, cancellationToken);
        var holiday = New(officeId, valid.Date.Value, valid.Name!, Enum.Parse<HolidayKind>(valid.Kind!));
        dbContext.Holidays.Add(holiday);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(holiday);
    }

    public async Task<HolidaySummary> UpdateAsync(
        Guid holidayId,
        string version,
        HolidayInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = HolidayRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var holiday = await LoadForChangeAsync(holidayId, version, cancellationToken);
        await EnsureDateFreeAsync(holiday.OfficeId, valid.Date!.Value, holidayId, cancellationToken);
        holiday.Date = valid.Date.Value;
        holiday.Name = valid.Name!;
        holiday.Kind = Enum.Parse<HolidayKind>(valid.Kind!);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(holiday);
    }

    public async Task DeleteAsync(Guid holidayId, string version, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var holiday = await LoadForChangeAsync(holidayId, version, cancellationToken);
        holiday.MarkDeleted(null, timeProvider.GetUtcNow().UtcDateTime);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<HolidayCopyResult> CopyAsync(HolidayCopy copy, CancellationToken cancellationToken = default)
    {
        HolidayRules.EnsureYear(copy.FromYear);
        HolidayRules.EnsureYear(copy.ToYear);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var officeId = await ActiveOfficeAsync(copy.OfficeId, cancellationToken);
        var source = await InYear(officeId, copy.FromYear).ToListAsync(cancellationToken);
        var taken = await InYear(officeId, copy.ToYear).Select(entry => entry.Date).ToListAsync(cancellationToken);
        var added = source
            .Select(entry => New(officeId, HolidayRules.CopyDate(entry.Date, copy.ToYear), entry.Name, entry.Kind))
            .DistinctBy(entry => entry.Date)
            .Where(entry => !taken.Contains(entry.Date))
            .ToList();
        dbContext.Holidays.AddRange(added);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new HolidayCopyResult(added.Count, source.Count - added.Count);
    }

    private static Holiday New(Guid officeId, DateOnly date, string name, HolidayKind kind) =>
        new() { OfficeId = officeId, Date = date, Name = name, Kind = kind };

    private static HolidaySummary ToSummary(Holiday holiday) => new(
        holiday.Id,
        holiday.OfficeId,
        holiday.Date,
        holiday.Name,
        holiday.Kind.ToString(),
        Convert.ToBase64String(holiday.RowVersion));

    private IQueryable<Holiday> InYear(Guid officeId, int year)
    {
        var first = new DateOnly(year, 1, 1);
        var last = new DateOnly(year, 12, 31);
        return dbContext.Holidays.Where(
            holiday => holiday.OfficeId == officeId && holiday.Date >= first && holiday.Date <= last);
    }

    private async Task<Guid> ActiveOfficeAsync(Guid? officeId, CancellationToken cancellationToken)
    {
        var office = await dbContext.Offices.AsNoTracking()
            .SingleOrDefaultAsync(entry => entry.Id == officeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        return office.IsActive ? office.Id : throw new DomainException(ErrorCodes.OfficeInactive);
    }

    private async Task EnsureDateFreeAsync(
        Guid officeId,
        DateOnly date,
        Guid? ownId,
        CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.Holidays.AnyAsync(
            entry => entry.OfficeId == officeId && entry.Date == date && entry.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.HolidayDuplicateDate);
        }
    }

    private async Task<Holiday> LoadForChangeAsync(
        Guid holidayId,
        string version,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var holiday = await dbContext.Holidays
            .SingleOrDefaultAsync(entry => entry.Id == holidayId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(holiday.RowVersion);
        if (!string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }

        var oldest = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-EditableDaysBack);
        return holiday.Date >= oldest ? holiday : throw new DomainException(ErrorCodes.HolidayTooOld);
    }
}
