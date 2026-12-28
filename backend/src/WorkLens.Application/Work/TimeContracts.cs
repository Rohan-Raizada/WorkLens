#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record LeaveInput(Guid? LeaveTypeId, DateOnly? FromDate, DateOnly? ToDate, bool? HalfDay, string? Reason);

public sealed record DecisionInput(bool? Approve, string? Comment);

public sealed record LeaveView(Guid Id, Guid EmployeeId, string EmployeeName, string TypeName, DateOnly FromDate, DateOnly ToDate, bool HalfDay, decimal Days, string? Reason, string Status, string? Comment);

public sealed record LeaveBalance(Guid LeaveTypeId, string TypeName, decimal Allowed, decimal Used, decimal Available);

/// <summary>Whether the caller's leave is counted against balances and earns comp-off.</summary>
public sealed record LeavePolicy(bool Counted);

public sealed record CompOffInput(DateOnly? WorkedDate, decimal? Days, string? Reason);

public sealed record CompOffView(Guid Id, string EmployeeName, DateOnly WorkedDate, decimal Days, string Reason, string Status);

public sealed record TimesheetView(Guid? Id, Guid EmployeeId, string EmployeeName, DateOnly WeekStart, string Status, int TotalMinutes, int ExpectedMinutes, string? Comment);

public sealed record EventInput(
    string? Title, string? Description, DateTime? StartsAt, DateTime? EndsAt, string? Location, int? Capacity,
    string? EventType = null, bool Mandatory = false, Guid? TeamId = null, Guid? ActivityTypeId = null);

public sealed record EventView(
    Guid Id, string Title, string? Description, DateTime StartsAt, DateTime EndsAt, string? Location, int? Capacity, string Status, int Registered, bool IsRegistered,
    string EventType, bool Mandatory, Guid? TeamId, Guid? ActivityTypeId);

public sealed record Attendee(Guid EmployeeId, string Name, bool Attended);

public interface ILeaveService
{
    Task<IReadOnlyList<LeaveView>> ListAsync(Guid callerId, bool team, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaveBalance>> BalancesAsync(Guid employeeId, int year, CancellationToken cancellationToken = default);
    Task<LeavePolicy> PolicyAsync(Guid callerId, CancellationToken cancellationToken = default);
    Task ApplyAsync(Guid callerId, LeaveInput input, CancellationToken cancellationToken = default);
    Task DecideAsync(Guid callerId, Guid leaveId, DecisionInput input, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid callerId, Guid leaveId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CompOffView>> CompOffsAsync(Guid callerId, bool team, CancellationToken cancellationToken = default);
    Task RequestCompOffAsync(Guid callerId, CompOffInput input, CancellationToken cancellationToken = default);
    Task DecideCompOffAsync(Guid callerId, Guid creditId, DecisionInput input, CancellationToken cancellationToken = default);
}

public interface ITimesheetService
{
    Task<TimesheetView> WeekAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimesheetView>> QueueAsync(Guid callerId, CancellationToken cancellationToken = default);
    Task SubmitAsync(Guid callerId, DateOnly date, CancellationToken cancellationToken = default);
    Task DecideAsync(Guid callerId, Guid timesheetId, DecisionInput input, CancellationToken cancellationToken = default);
    Task UnlockAsync(Guid callerId, Guid timesheetId, TextInput input, CancellationToken cancellationToken = default);
}

public interface IEventService
{
    Task<IReadOnlyList<EventView>> ListAsync(Guid callerId, CancellationToken cancellationToken = default);
    Task SaveAsync(Guid callerId, Guid? eventId, EventInput input, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid callerId, Guid eventId, CancellationToken cancellationToken = default);
    Task RegisterAsync(Guid callerId, Guid eventId, bool join, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Attendee>> AttendeesAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task MarkAttendanceAsync(Guid callerId, Guid eventId, Guid employeeId, bool attended, CancellationToken cancellationToken = default);
}
