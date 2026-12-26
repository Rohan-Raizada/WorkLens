#pragma warning disable MA0048 // Small related records of the time and event modules are kept together.
using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

public sealed class LeaveRequest : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }
    public required Guid LeaveTypeId { get; init; }
    public required DateOnly FromDate { get; init; }
    public required DateOnly ToDate { get; init; }
    public bool HalfDay { get; init; }
    public required decimal Days { get; init; }
    public string? Reason { get; init; }
    public required string Status { get; set; }
    public Guid? DecidedById { get; set; }
    public string? Comment { get; set; }
}

public sealed class CompOffCredit : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }
    public required DateOnly WorkedDate { get; init; }
    public required decimal Days { get; init; }
    public required string Reason { get; init; }
    public required string Status { get; set; }
    public Guid? DecidedById { get; set; }
}

public sealed class Timesheet : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }
    public required DateOnly WeekStart { get; init; }
    public required string Status { get; set; }
    public int TotalMinutes { get; set; }
    public Guid? DecidedById { get; set; }
    public string? Comment { get; set; }
}

public sealed class CompanyEvent : AuditableEntityBase
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public required DateTime StartsAt { get; set; }
    public required DateTime EndsAt { get; set; }
    public string? Location { get; set; }
    public int? Capacity { get; set; }
    public string EventType { get; set; } = "MEETING";
    public bool Mandatory { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? ActivityTypeId { get; set; }
    public required string Status { get; set; }
}

public sealed class EventRegistration : AuditableEntityBase
{
    public required Guid EventId { get; init; }
    public required Guid EmployeeId { get; init; }
    public bool Attended { get; set; }
}

public sealed class TimesheetCorrection : AuditableEntityBase
{
    public required Guid TimesheetId { get; init; }
    public required Guid RequestedById { get; init; }
    public required string Reason { get; init; }
    public required string Changes { get; init; }
    public required string Status { get; set; }
    public Guid? DecidedById { get; set; }
    public string? Comment { get; set; }
}
