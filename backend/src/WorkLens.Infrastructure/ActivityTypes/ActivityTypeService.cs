using Microsoft.EntityFrameworkCore;
using WorkLens.Application.ActivityTypes;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.ActivityTypes;

/// <summary>Reads and changes activity types, one write at a time inside a transaction.</summary>
public sealed class ActivityTypeService(WorkLensDbContext dbContext, AccountAccess access) : IActivityTypeService
{
    public async Task<IReadOnlyList<ActivityTypeSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var types = await dbContext.ActivityTypes.AsNoTracking()
            .OrderBy(type => type.Name)
            .ToListAsync(cancellationToken);
        return [.. types.Select(ToSummary)];
    }

    public async Task<ActivityTypeSummary> CreateAsync(
        ActivityTypeInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = ActivityTypeRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        if (await dbContext.ActivityTypes.AnyAsync(entry => entry.Code == valid.Code, cancellationToken))
        {
            throw new DomainException(ErrorCodes.ActivityTypeCodeExists);
        }

        await EnsureNameFreeAsync(valid.Name!, ownId: null, cancellationToken);
        await EnsureCategoryUsableAsync(valid.DefaultWorkCategoryId, cancellationToken);
        var type = new ActivityType { Code = valid.Code!, Name = valid.Name!, Bucket = BucketOf(valid) };
        Apply(type, valid);
        dbContext.ActivityTypes.Add(type);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(type);
    }

    public async Task<ActivityTypeSummary> UpdateAsync(
        Guid typeId,
        string version,
        ActivityTypeInput input,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var type = await LoadForChangeAsync(typeId, version, cancellationToken);
        // The code never changes, whatever was sent.
        var valid = ActivityTypeRules.Validate(input with { Code = type.Code });
        await EnsureNameFreeAsync(valid.Name!, typeId, cancellationToken);
        // A category that was retired after it was chosen may stay.
        if (valid.DefaultWorkCategoryId != type.DefaultWorkCategoryId)
        {
            await EnsureCategoryUsableAsync(valid.DefaultWorkCategoryId, cancellationToken);
        }

        Apply(type, valid);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(type);
    }

    public async Task<ActivityTypeSummary> SetActiveAsync(
        Guid typeId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var type = await LoadForChangeAsync(typeId, version, cancellationToken);
        type.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(type);
    }

    private static ReportingBucket BucketOf(ActivityTypeInput valid) =>
        Enum.Parse<ReportingBucket>(valid.Bucket!);

    private static void Apply(ActivityType type, ActivityTypeInput valid)
    {
        type.Name = valid.Name!;
        type.Bucket = BucketOf(valid);
        type.DefaultWorkCategoryId = valid.DefaultWorkCategoryId;
        type.CountsAsWork = valid.CountsAsWork;
        type.Mandatory = valid.Mandatory;
        type.NonBillable = valid.NonBillable;
        type.DefaultDurationMinutes = valid.DefaultDurationMinutes;
    }

    private static ActivityTypeSummary ToSummary(ActivityType type) => new()
    {
        Id = type.Id,
        Code = type.Code,
        Name = type.Name,
        Bucket = type.Bucket.ToString(),
        DefaultWorkCategoryId = type.DefaultWorkCategoryId,
        CountsAsWork = type.CountsAsWork,
        Mandatory = type.Mandatory,
        NonBillable = type.NonBillable,
        DefaultDurationMinutes = type.DefaultDurationMinutes,
        IsActive = type.IsActive,
        Version = Convert.ToBase64String(type.RowVersion),
    };

    private async Task EnsureNameFreeAsync(string name, Guid? ownId, CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.ActivityTypes.AnyAsync(
            entry => entry.Name == name && entry.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.ActivityTypeNameExists);
        }
    }

    private async Task EnsureCategoryUsableAsync(Guid? categoryId, CancellationToken cancellationToken)
    {
        if (categoryId is null)
        {
            return;
        }

        var category = await dbContext.WorkCategories.AsNoTracking()
            .SingleOrDefaultAsync(entry => entry.Id == categoryId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.CategoryNotFound);
        if (!category.IsActive)
        {
            throw new DomainException(ErrorCodes.CategoryInactive);
        }
    }

    private async Task<ActivityType> LoadForChangeAsync(
        Guid typeId,
        string version,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var type = await dbContext.ActivityTypes
            .SingleOrDefaultAsync(entry => entry.Id == typeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(type.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? type
            : throw DomainException.ConcurrencyConflict(current);
    }
}
