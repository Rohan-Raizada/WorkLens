namespace WorkLens.Application.Projects;

public sealed record ProjectHistoryEntry(
    string FromStatus,
    string ToStatus,
    string ChangedByName,
    DateTime ChangedUtc,
    string? Reason);
