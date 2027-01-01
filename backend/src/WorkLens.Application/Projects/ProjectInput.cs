namespace WorkLens.Application.Projects;

/// <summary>What is entered for a project. The code is fixed once created.</summary>
public sealed record ProjectInput(
    string? Name,
    string? Code,
    string? Type,
    string? Description,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? EstimatedHours,
    Guid? OwnerId);
