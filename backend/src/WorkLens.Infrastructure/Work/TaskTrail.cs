using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>The time logged on a task and what changed on it, for the task page (TSK-07).</summary>
internal static class TaskTrail
{
    private static readonly (string Property, string Label)[] Tracked =
    [
        (nameof(WorkTask.Status), "Status"), (nameof(WorkTask.Priority), "Priority"), (nameof(WorkTask.Title), "Title"),
        (nameof(WorkTask.DueDate), "Due date"), (nameof(WorkTask.EstimateHours), "Estimate"), (nameof(WorkTask.AssigneeId), "Assignee"),
    ];

    public static async Task<TaskView> AddAsync(WorkLensDbContext db, TaskView view, CancellationToken cancellationToken)
    {
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        var logs = await db.Set<WorkLog>().AsNoTracking().Where(log => log.TaskId == view.Id).OrderByDescending(log => log.WorkDate).ToListAsync(cancellationToken);
        var id = view.Id.ToString();
        var audit = await db.AuditLogEntries.AsNoTracking().Where(entry => entry.EntityName == nameof(WorkTask) && entry.EntityId == id)
            .OrderByDescending(entry => entry.OccurredUtc).Take(100).ToListAsync(cancellationToken);
        return view with
        {
            Logs = [.. logs.Select(log => new TaskLogView(log.WorkDate, names.GetValueOrDefault(log.EmployeeId, string.Empty), log.Minutes, log.Note))],
            History =
            [
                .. audit.Select(entry => new TaskChangeView(
                    entry.OccurredUtc,
                    entry.ActorUserId is { } actor ? names.GetValueOrDefault(actor, string.Empty) : "System",
                    Describe(entry.OldValuesJson, entry.NewValuesJson, names)))
                    .Where(change => change.Change.Length > 0),
            ],
        };
    }

    private static string Describe(string? before, string? after, Dictionary<Guid, string> names)
    {
        if (before is null)
        {
            return "Created the task";
        }

        if (after is null)
        {
            return "Deleted the task";
        }

        using var old = JsonDocument.Parse(before);
        using var now = JsonDocument.Parse(after);
        var changes = Tracked
            .Select(field => (field.Label, From: Read(old, field.Property, names), To: Read(now, field.Property, names)))
            .Where(field => !string.Equals(field.From, field.To, StringComparison.Ordinal))
            .Select(field => $"{field.Label}: {field.From} → {field.To}");
        return string.Join("; ", changes);
    }

    private static string Read(JsonDocument document, string property, Dictionary<Guid, string> names)
    {
        var found = document.RootElement.EnumerateObject().FirstOrDefault(item => string.Equals(item.Name, property, StringComparison.OrdinalIgnoreCase));
        if (found.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return "none";
        }

        var text = found.Value.ToString();
        return Guid.TryParse(text, out var person) && names.TryGetValue(person, out var name) ? name : text;
    }
}
