namespace WorkLens.Application.BlockerTypes;

public sealed record BlockerTypeSummary(Guid Id, string Code, string Name, bool IsActive, string Version);
