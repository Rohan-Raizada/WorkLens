namespace WorkLens.Application.Teams;

public sealed record TeamSummary(
    Guid Id,
    string Name,
    string? Description,
    Guid? LeadId,
    string? LeadName,
    bool IsActive,
    int MemberCount,
    string Version);
