#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record WorkLogInput(Guid? ProjectId, Guid? TaskId, Guid? ActivityTypeId, DateOnly? WorkDate, int? Minutes, string? Note, string? HolidayReason = null);

public sealed record WorkLogView(Guid Id, DateOnly WorkDate, Guid? ProjectId, string ProjectName, Guid? TaskId, string? TaskKey, Guid ActivityTypeId, string ActivityName, int Minutes, string? Note, Guid? EventId, string? HolidayReason);

public sealed record DayTotal(DateOnly Date, int ExpectedMinutes, int LoggedMinutes);

public sealed record WorkLogRange(IReadOnlyList<WorkLogView> Logs, IReadOnlyList<DayTotal> Days, int LimitMinutes, int WarningMinutes, DateOnly EditableFrom);

public sealed record BlockerInput(Guid? TaskId, Guid? BlockerTypeId, string? Description, Guid? OwnerId, string? Severity = null);

public sealed record BlockerView(
    Guid Id, Guid TaskId, string TaskKey, string TypeName, string Description, string RaisedBy, Guid? OwnerId, string? OwnerName,
    string Status, string? Resolution, DateTime RaisedUtc, DateTime? ResolvedUtc, string Severity, int AgeDays, bool Escalated);

public interface IWorkLogService
{
    Task<WorkLogRange> RangeAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task SaveAsync(Guid callerId, Guid? logId, WorkLogInput input, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid callerId, Guid logId, CancellationToken cancellationToken = default);
}

public interface IBlockerService
{
    Task<IReadOnlyList<BlockerView>> ListAsync(Guid callerId, string? status, CancellationToken cancellationToken = default);
    Task RaiseAsync(Guid callerId, BlockerInput input, CancellationToken cancellationToken = default);
    Task ResolveAsync(Guid callerId, Guid blockerId, TextInput input, CancellationToken cancellationToken = default);
}

public sealed record NotificationView(Guid Id, string Title, string Link, DateTime AtUtc, bool IsRead);

public sealed record NotificationList(int Unread, IReadOnlyList<NotificationView> Items);

public interface INotificationService
{
    Task<NotificationList> ListAsync(Guid callerId, CancellationToken cancellationToken = default);
    Task ReadAsync(Guid callerId, Guid? notificationId, CancellationToken cancellationToken = default);
}

public interface IPhotoService
{
    Task<byte[]?> GetAsync(Guid employeeId, CancellationToken cancellationToken = default);
    Task SaveAsync(Guid employeeId, byte[] upload, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid employeeId, CancellationToken cancellationToken = default);
}
