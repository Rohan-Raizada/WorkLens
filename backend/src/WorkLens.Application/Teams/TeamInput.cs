namespace WorkLens.Application.Teams;

public sealed record TeamInput(string? Name, string? Description, Guid? LeadId, bool? IsActive);
