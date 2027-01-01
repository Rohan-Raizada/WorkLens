namespace WorkLens.Application.Projects;

public sealed record ProjectStatusChange(string? ToStatus, string? Reason);
