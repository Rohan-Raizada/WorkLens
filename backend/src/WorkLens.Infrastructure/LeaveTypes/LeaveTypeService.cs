using Microsoft.EntityFrameworkCore;
using WorkLens.Application.LeaveTypes;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.LeaveTypes;

/// <summary>Reads and changes leave types, one write at a time inside a transaction.</summary>
public sealed class LeaveTypeService(
    WorkLensDbContext dbContext,
    AccountAccess access,
    TimeProvider timeProvider) : ILeaveTypeService
{
    public async Task<IReadOnlyList<LeaveTypeSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var types = await dbContext.LeaveTypes.AsNoTracking()
            .OrderBy(type => type.Name)
            .ToListAsync(cancellationToken);
        var entitlements = await dbContext.LeaveTypeEntitlements.AsNoTracking().ToListAsync(cancellationToken);
        return [.. types.Select(type => ToSummary(type, entitlements))];
    }

    public async Task<LeaveTypeSummary> CreateAsync(
        LeaveTypeInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = LeaveTypeRules.Validate(input, Year());
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        await EnsureFreeAsync(valid, ownId: null, cancellationToken);
        var type = new LeaveType { Code = valid.Code!, Name = valid.Name!, Behavior = BehaviorOf(valid) };
        Apply(type, valid);
        await EnsureSingleCompOffAsync(type, cancellationToken);
        dbContext.LeaveTypes.Add(type);
        await SetEntitlementAsync(type.Id, valid, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await SummaryAsync(type, cancellationToken);
    }

    public async Task<LeaveTypeSummary> UpdateAsync(
        Guid typeId,
        string version,
        LeaveTypeInput input,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var type = await LoadForChangeAsync(typeId, version, cancellationToken);
        // The code never changes, whatever was sent.
        var valid = LeaveTypeRules.Validate(input with { Code = type.Code }, Year());
        await EnsureFreeAsync(valid, typeId, cancellationToken);
        Apply(type, valid);
        await EnsureSingleCompOffAsync(type, cancellationToken);
        await SetEntitlementAsync(typeId, valid, cancellationToken);
        // Saved even when only the entitlement changed, so the version moves on.
        dbContext.Entry(type).State = EntityState.Modified;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await SummaryAsync(type, cancellationToken);
    }

    public async Task<LeaveTypeSummary> SetActiveAsync(
        Guid typeId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var type = await LoadForChangeAsync(typeId, version, cancellationToken);
        type.IsActive = isActive;
        await EnsureSingleCompOffAsync(type, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await SummaryAsync(type, cancellationToken);
    }

    private static LeaveBehavior BehaviorOf(LeaveTypeInput valid) => Enum.Parse<LeaveBehavior>(valid.Behavior!);

    private static void Apply(LeaveType type, LeaveTypeInput valid)
    {
        type.Name = valid.Name!;
        type.Behavior = BehaviorOf(valid);
        type.RequiresApproval = valid.RequiresApproval;
        type.DeductsFromBalance = valid.DeductsFromBalance;
        type.AllowHalfDay = valid.AllowHalfDay;
        type.AllowNegativeBalance = valid.AllowNegativeBalance;
        type.ReasonRequiredAfterDays = valid.ReasonRequiredAfterDays;
        type.CarryForwardDays = valid.CarryForwardDays;
    }

    private static LeaveTypeSummary ToSummary(LeaveType type, IEnumerable<LeaveTypeEntitlement> all) => new()
    {
        Id = type.Id,
        Code = type.Code,
        Name = type.Name,
        Behavior = type.Behavior.ToString(),
        RequiresApproval = type.RequiresApproval,
        DeductsFromBalance = type.DeductsFromBalance,
        AllowHalfDay = type.AllowHalfDay,
        AllowNegativeBalance = type.AllowNegativeBalance,
        ReasonRequiredAfterDays = type.ReasonRequiredAfterDays,
        CarryForwardDays = type.CarryForwardDays,
        Entitlements =
        [
            .. all.Where(entry => entry.LeaveTypeId == type.Id)
                .OrderBy(entry => entry.FromYear)
                .Select(entry => new LeaveEntitlement(entry.FromYear, entry.Days)),
        ],
        IsActive = type.IsActive,
        Version = Convert.ToBase64String(type.RowVersion),
    };

    private int Year() => timeProvider.GetUtcNow().Year;

    private async Task<LeaveTypeSummary> SummaryAsync(LeaveType type, CancellationToken cancellationToken) =>
        ToSummary(type, await dbContext.LeaveTypeEntitlements.AsNoTracking()
            .Where(entry => entry.LeaveTypeId == type.Id)
            .ToListAsync(cancellationToken));

    private async Task SetEntitlementAsync(Guid typeId, LeaveTypeInput valid, CancellationToken cancellationToken)
    {
        if (valid.AnnualEntitlementDays is not { } days || valid.EffectiveFromYear is not { } year)
        {
            return;
        }

        var existing = await dbContext.LeaveTypeEntitlements
            .SingleOrDefaultAsync(entry => entry.LeaveTypeId == typeId && entry.FromYear == year, cancellationToken);
        if (existing is null)
        {
            dbContext.LeaveTypeEntitlements.Add(
                new LeaveTypeEntitlement { LeaveTypeId = typeId, FromYear = year, Days = days });
        }
        else
        {
            existing.Days = days;
        }
    }

    private async Task EnsureFreeAsync(LeaveTypeInput valid, Guid? ownId, CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.LeaveTypes.AnyAsync(
            entry => (entry.Code == valid.Code || entry.Name == valid.Name) && entry.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.LeaveTypeCodeExists);
        }
    }

    private async Task EnsureSingleCompOffAsync(LeaveType type, CancellationToken cancellationToken)
    {
        if (!type.IsActive || type.Behavior != LeaveBehavior.CompOff)
        {
            return;
        }

        var another = await dbContext.LeaveTypes.AnyAsync(
            entry => entry.Id != type.Id && entry.IsActive && entry.Behavior == LeaveBehavior.CompOff,
            cancellationToken);
        if (another)
        {
            throw new DomainException(ErrorCodes.LeaveTypeCompOffExists);
        }
    }

    private async Task<LeaveType> LoadForChangeAsync(
        Guid typeId,
        string version,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var type = await dbContext.LeaveTypes
            .SingleOrDefaultAsync(entry => entry.Id == typeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(type.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? type
            : throw DomainException.ConcurrencyConflict(current);
    }
}
