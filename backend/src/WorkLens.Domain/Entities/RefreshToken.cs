using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>Hashed refresh token belonging to a rotation family (AUTH-02).</summary>
public sealed class RefreshToken : EntityBase
{
    public required Guid EmployeeId { get; init; }

    public Employee Employee { get; init; } = null!;

    public required Guid FamilyId { get; init; }

    public required string TokenHash { get; init; }

    public required DateTime CreatedUtc { get; init; }

    public required DateTime ExpiresUtc { get; init; }

    public DateTime? RevokedUtc { get; set; }

    public Guid? ReplacedByTokenId { get; set; }
}
