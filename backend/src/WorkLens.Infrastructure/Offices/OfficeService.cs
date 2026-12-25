using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Offices;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Offices;

/// <summary>Reads and changes offices, one write at a time inside a transaction.</summary>
public sealed class OfficeService(WorkLensDbContext dbContext, AccountAccess access) : IOfficeService
{
    public async Task<IReadOnlyList<OfficeSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var offices = await dbContext.Offices.AsNoTracking()
            .OrderBy(office => office.Name)
            .ToListAsync(cancellationToken);
        var staff = await dbContext.Employees.AsNoTracking()
            .Where(employee => employee.IsActive && employee.OfficeId != null)
            .GroupBy(employee => employee.OfficeId!.Value)
            .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        return [.. offices.Select(office => ToSummary(office, staff.GetValueOrDefault(office.Id)))];
    }

    public async Task<OfficeSummary> CreateAsync(OfficeInput input, CancellationToken cancellationToken = default)
    {
        var valid = OfficeRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        if (await dbContext.Offices.AnyAsync(office => office.Code == valid.Code, cancellationToken))
        {
            throw new DomainException(ErrorCodes.OfficeCodeExists);
        }

        await EnsureNameFreeAsync(valid.Name!, ownId: null, cancellationToken);
        var isFirst = !await dbContext.Offices.AnyAsync(office => office.IsActive, cancellationToken);
        var created = new Office { Code = valid.Code!, Name = valid.Name!, TimeZoneId = valid.TimeZoneId! };
        dbContext.Offices.Add(created);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (isFirst)
        {
            await TakeInEveryoneAsync(created.Id, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return await SummaryAsync(created.Id, cancellationToken);
    }

    public async Task<OfficeSummary> UpdateAsync(
        Guid officeId,
        string version,
        OfficeInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = OfficeRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var office = await LoadForChangeAsync(officeId, version, cancellationToken);
        await EnsureNameFreeAsync(valid.Name!, officeId, cancellationToken);
        if (!string.Equals(office.TimeZoneId, valid.TimeZoneId, StringComparison.Ordinal)
            && await dbContext.Employees.AnyAsync(entry => entry.OfficeId == officeId, cancellationToken))
        {
            throw new DomainException(ErrorCodes.OfficeTimezoneLocked);
        }

        office.Name = valid.Name!;
        office.TimeZoneId = valid.TimeZoneId!;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await SummaryAsync(officeId, cancellationToken);
    }

    public async Task DeactivateAsync(Guid officeId, string version, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var office = await LoadForChangeAsync(officeId, version, cancellationToken);
        var hasStaff = await dbContext.Employees.AnyAsync(
            entry => entry.OfficeId == officeId && entry.IsActive, cancellationToken);
        if (hasStaff)
        {
            throw new DomainException(ErrorCodes.OfficeInUse);
        }

        var hasAnother = await dbContext.Offices.AnyAsync(
            entry => entry.IsActive && entry.Id != officeId, cancellationToken);
        if (!hasAnother)
        {
            throw new DomainException(ErrorCodes.LastActiveOffice);
        }

        office.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static OfficeSummary ToSummary(Office office, int staffCount) => new()
    {
        Id = office.Id,
        Code = office.Code,
        Name = office.Name,
        TimeZoneId = office.TimeZoneId,
        IsActive = office.IsActive,
        StaffCount = staffCount,
        Version = Convert.ToBase64String(office.RowVersion),
    };

    private async Task<OfficeSummary> SummaryAsync(Guid officeId, CancellationToken cancellationToken) =>
        (await ListAsync(cancellationToken)).Single(office => office.Id == officeId);

    // One at a time, so each change reaches the audit log.
    private async Task TakeInEveryoneAsync(Guid officeId, CancellationToken cancellationToken)
    {
        var people = await dbContext.Employees
            .Where(employee => employee.OfficeId == null)
            .ToListAsync(cancellationToken);
        people.ForEach(employee => employee.OfficeId = officeId);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureNameFreeAsync(string name, Guid? ownId, CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.Offices.AnyAsync(
            office => office.Name == name && office.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.OfficeNameExists);
        }
    }

    private async Task<Office> LoadForChangeAsync(Guid officeId, string version, CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var office = await dbContext.Offices.SingleOrDefaultAsync(entry => entry.Id == officeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(office.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? office
            : throw DomainException.ConcurrencyConflict(current);
    }
}
