#pragma warning disable MA0048 // Small related records of the daily-work modules are kept together.
using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

public sealed class Notification : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }
    public required string Title { get; init; }
    public required string Link { get; init; }
    public DateTime? ReadUtc { get; set; }
    public DateTime? EmailedUtc { get; set; }
}

public sealed class WorkTask : AuditableEntityBase
{
    public required string Key { get; init; }
    public required Guid ProjectId { get; init; }
    public required int Number { get; init; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public required string Priority { get; set; }
    public required string Status { get; set; }
    public string? StatusBeforeBlock { get; set; }
    public decimal? EstimateHours { get; set; }
    public DateOnly? DueDate { get; set; }
    public Guid? AssigneeId { get; set; }
}

public sealed class TaskComment : AuditableEntityBase
{
    public required Guid TaskId { get; init; }
    public required Guid AuthorId { get; init; }
    public required string Text { get; init; }
}

public sealed class WorkLog : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }
    public required DateOnly WorkDate { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? EventId { get; init; }
    public Guid? TaskId { get; set; }
    public required Guid ActivityTypeId { get; set; }
    public required int Minutes { get; set; }
    public string? Note { get; set; }

    /// <summary>Why the time was worked on a holiday or weekly off.</summary>
    public string? HolidayReason { get; set; }
}

public sealed class Blocker : AuditableEntityBase
{
    public required Guid TaskId { get; init; }
    public required Guid BlockerTypeId { get; init; }
    public required string Description { get; init; }
    public required Guid RaisedById { get; init; }
    public Guid? OwnerId { get; set; }
    public string Severity { get; set; } = "MEDIUM";
    public DateTime? EscalatedUtc { get; set; }
    public required string Status { get; set; }
    public string? Resolution { get; set; }
    public DateTime? ResolvedUtc { get; set; }
}

public sealed class EmployeePhoto : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }
    public required byte[] Image { get; set; }
}
