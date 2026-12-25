namespace WorkLens.Application.ActivityTypes;

/// <summary>What an administrator enters for an activity type. The code is read only on create.</summary>
public sealed record ActivityTypeInput(
    string? Code,
    string? Name,
    string? Bucket,
    Guid? DefaultWorkCategoryId,
    bool CountsAsWork,
    bool Mandatory,
    bool NonBillable,
    int? DefaultDurationMinutes);
