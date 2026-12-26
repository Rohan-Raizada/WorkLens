#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record TaskInput(Guid? ProjectId, string? Title, string? Description, string? Priority, decimal? EstimateHours, DateOnly? DueDate, Guid? AssigneeId);

public sealed record TaskStatusInput(string? ToStatus, string? Reason);

public sealed record TextInput(string? Text);

public sealed record TaskFilter(Guid? ProjectId, string? Status, bool Mine, string? Search);

public sealed record CommentView(string Author, string Text, DateTime AtUtc);

public sealed record TaskLogView(DateOnly WorkDate, string Person, int Minutes, string? Note);

public sealed record TaskChangeView(DateTime AtUtc, string Actor, string Change);

public sealed record TaskView(
    Guid Id, string Key, Guid ProjectId, string ProjectName, string Title, string? Description, string Priority, string Status,
    decimal? EstimateHours, decimal ActualHours, DateOnly? DueDate, Guid? AssigneeId, string? AssigneeName,
    IReadOnlyList<string> AllowedStatuses, IReadOnlyList<CommentView> Comments,
    IReadOnlyList<TaskLogView>? Logs = null, IReadOnlyList<TaskChangeView>? History = null);

public sealed record LookupItem(Guid Id, string Name);

public interface ITaskService
{
    Task<IReadOnlyList<TaskView>> ListAsync(Guid callerId, TaskFilter filter, CancellationToken cancellationToken = default);
    Task<TaskView> GetAsync(Guid callerId, Guid taskId, CancellationToken cancellationToken = default);
    Task<TaskView> CreateAsync(Guid callerId, TaskInput input, CancellationToken cancellationToken = default);
    Task<TaskView> UpdateAsync(Guid callerId, Guid taskId, TaskInput input, CancellationToken cancellationToken = default);
    Task<TaskView> MoveAsync(Guid callerId, Guid taskId, TaskStatusInput input, CancellationToken cancellationToken = default);
    Task<TaskView> CommentAsync(Guid callerId, Guid taskId, TextInput input, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> LookupAsync(string kind, Guid callerId, Guid? projectId, CancellationToken cancellationToken = default);
}
