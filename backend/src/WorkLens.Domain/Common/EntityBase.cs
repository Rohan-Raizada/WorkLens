namespace WorkLens.Domain.Common;

/// <summary>Base type for all database entities using application-generated GUIDv7 identifiers.</summary>
public abstract class EntityBase
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
}
